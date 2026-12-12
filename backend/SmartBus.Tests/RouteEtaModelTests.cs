using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using SmartBus.API.Endpoints;
using SmartBus.API.Services;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.PassengerTransit;
using SmartBus.Application.Features.PassengerTransit.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

/// <summary>ETA from the exported model table (route 654 only) with the timetable formula as the fallback.</summary>
public class RouteEtaModelTests
{
    private sealed class TestHost : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "SmartBus.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class FakeModel(double? minutes, bool throws = false) : IRouteEtaModel
    {
        public double? EstimateMinutes(string routeId, IReadOnlyList<Stop> orderedStops, int busSeq, int targetSeq,
            DateTime utcNow, decimal? busLatitude, decimal? busLongitude)
            => throws ? throw new InvalidOperationException("model broke") : minutes;
    }

    // Friday 08:00 in Sri Lanka (UTC+5:30), a morning peak
    private static readonly DateTime FridayMorningUtc = new(2026, 12, 11, 2, 30, 0, DateTimeKind.Utc);

    private static string ShippedFolder => Path.Combine(AppContext.BaseDirectory, "EtaModels");

    private static EtaTableModel LoadModel(string? folder = null, string? enabled = null)
    {
        var settings = new Dictionary<string, string?> { ["EtaModel:Folder"] = folder ?? ShippedFolder };
        if (enabled is not null) settings["EtaModel:Enabled"] = enabled;
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new EtaTableModel(config, new TestHost(), NullLogger<EtaTableModel>.Instance);
    }

    private static List<string> TableStopNames()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(ShippedFolder, "eta_table_kandy_654.json")));
        return doc.RootElement.GetProperty("stops").EnumerateArray().Select(e => e.GetString()!).ToList();
    }

    private static List<Stop> Route654Stops(string routeId = "ROUTE-654") =>
        TableStopNames().Select((name, i) => new Stop
        {
            StopId = $"STOP-654-{i + 1:00}", RouteId = routeId, Name = name,
            Latitude = 7.29m + i * 0.005m, Longitude = 80.63m + i * 0.008m, SequenceOrder = i + 1
        }).ToList();

    // ---------- the lookup table ----------

    [Fact]
    public void Table_IsShippedWithTheApi()
    {
        Assert.True(File.Exists(Path.Combine(ShippedFolder, "eta_table_kandy_654.json")),
            "eta_table_kandy_654.json must be copied next to the API (see SmartBus.API.csproj).");
    }

    [Fact]
    public void Estimate_WholeTrip_IsPlausibleForThe53MinuteRoute()
    {
        var minutes = LoadModel().EstimateMinutes("ROUTE-654", Route654Stops(), 1, 16, FridayMorningUtc, null, null);

        Assert.NotNull(minutes);
        Assert.InRange(minutes!.Value, 30, 60);
    }

    [Fact]
    public void Estimate_FurtherStopTakesLonger()
    {
        var model = LoadModel();
        var stops = Route654Stops();

        var near = model.EstimateMinutes("ROUTE-654", stops, 1, 4, FridayMorningUtc, null, null)!.Value;
        var far = model.EstimateMinutes("ROUTE-654", stops, 1, 12, FridayMorningUtc, null, null)!.Value;

        Assert.True(far > near);
    }

    [Fact]
    public void Estimate_BusAlmostAtNextStop_CountsOnlyTheDistanceLeft()
    {
        var model = LoadModel();
        var stops = Route654Stops();
        var next = stops[1];

        var atStart = model.EstimateMinutes("ROUTE-654", stops, 1, 2, FridayMorningUtc, null, null)!.Value;
        var almostThere = model.EstimateMinutes("ROUTE-654", stops, 1, 2, FridayMorningUtc, next.Latitude, next.Longitude)!.Value;

        Assert.True(atStart > 0.5);
        Assert.True(almostThere < 0.05);
    }

    [Fact]
    public void Estimate_PeakDiffersFromNight()
    {
        var model = LoadModel();
        var stops = Route654Stops();
        var night = new DateTime(2026, 12, 11, 18, 30, 0, DateTimeKind.Utc); // 00:00 Saturday local

        var peak = model.EstimateMinutes("ROUTE-654", stops, 1, 16, FridayMorningUtc, null, null)!.Value;
        var late = model.EstimateMinutes("ROUTE-654", stops, 1, 16, night, null, null)!.Value;

        Assert.NotEqual(Math.Round(peak, 1), Math.Round(late, 1));
    }

    [Fact]
    public void Estimate_OtherRoute_IsNotCovered()
    {
        Assert.Null(LoadModel().EstimateMinutes("ROUTE-750", Route654Stops("ROUTE-750"), 1, 5, FridayMorningUtc, null, null));
    }

    [Fact]
    public void Estimate_StopListDiffersFromTrainedRoute_IsNotCovered()
    {
        var model = LoadModel();

        var renamed = Route654Stops();
        renamed[5].Name = "Somewhere else";
        Assert.Null(model.EstimateMinutes("ROUTE-654", renamed, 1, 10, FridayMorningUtc, null, null));

        var shorter = Route654Stops().Take(10).ToList();
        Assert.Null(model.EstimateMinutes("ROUTE-654", shorter, 1, 5, FridayMorningUtc, null, null));
    }

    [Theory]
    [InlineData(0, 5)]   // before the first stop
    [InlineData(5, 5)]   // already there
    [InlineData(7, 3)]   // already passed
    [InlineData(1, 17)]  // beyond the last stop
    public void Estimate_InvalidStopPair_IsNotCovered(int busSeq, int targetSeq)
    {
        Assert.Null(LoadModel().EstimateMinutes("ROUTE-654", Route654Stops(), busSeq, targetSeq, FridayMorningUtc, null, null));
    }

    [Fact]
    public void Loading_DisabledMissingFolderOrBrokenFile_MeansNoModelNotAnError()
    {
        var stops = Route654Stops();
        Assert.Null(LoadModel(enabled: "false").EstimateMinutes("ROUTE-654", stops, 1, 5, FridayMorningUtc, null, null));
        Assert.Null(LoadModel(folder: Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()))
            .EstimateMinutes("ROUTE-654", stops, 1, 5, FridayMorningUtc, null, null));

        var broken = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(broken, "bad.json"), "{ \"routeId\": \"ROUTE-654\", \"minutes\": [] }");
            File.WriteAllText(Path.Combine(broken, "worse.json"), "not json");
            Assert.Null(LoadModel(folder: broken).EstimateMinutes("ROUTE-654", stops, 1, 5, FridayMorningUtc, null, null));
        }
        finally { Directory.Delete(broken, true); }
    }

    // ---------- model with formula fallback ----------

    private static (int? Eta, string Status, string Source) Eta(IRouteEtaModel? model, int busSeq = 1, int targetSeq = 5)
        => PassengerTransitHelpers.CalculateEta(model, "ROUTE-654", Route654Stops(), busSeq, targetSeq, 16, 53, null, null, null, null);

    [Fact]
    public void CalculateEta_ModelAnswers_UsesModel()
    {
        var (eta, status, source) = Eta(new FakeModel(12.4));

        Assert.Equal(12, eta);
        Assert.Equal("EnRoute", status);
        Assert.Equal("model", source);
    }

    [Fact]
    public void CalculateEta_ModelEtaUnderThreeMinutes_IsArrivingSoon()
    {
        var (eta, status, _) = Eta(new FakeModel(2.2));

        Assert.Equal(2, eta);
        Assert.Equal("ArrivingSoon", status);
    }

    [Fact]
    public void CalculateEta_ModelNotCovering_FallsBackToFormula()
    {
        var expected = PassengerTransitHelpers.CalculateDynamicEta(1, 5, 16, 53);

        var (eta, status, source) = Eta(new FakeModel(null));

        Assert.Equal(expected.EtaMinutes, eta);
        Assert.Equal(expected.EtaStatus, status);
        Assert.Equal("timetable", source);
    }

    [Fact]
    public void CalculateEta_ModelThrows_FallsBackToFormula()
    {
        var expected = PassengerTransitHelpers.CalculateDynamicEta(1, 5, 16, 53);

        var (eta, _, source) = Eta(new FakeModel(9, throws: true));

        Assert.Equal(expected.EtaMinutes, eta);
        Assert.Equal("timetable", source);
    }

    [Fact]
    public void CalculateEta_NoModelRegistered_UsesFormula()
    {
        var (_, _, source) = Eta(null);
        Assert.Equal("timetable", source);
    }

    [Fact]
    public void CalculateEta_BusAlreadyPassedOrAtStop_KeepsFormulaStatus()
    {
        Assert.Equal((null, "Departed", "timetable"), Eta(new FakeModel(5), busSeq: 7, targetSeq: 3));
        Assert.Equal((0, "AtStation", "timetable"), Eta(new FakeModel(5), busSeq: 4, targetSeq: 4));
    }

    // ---------- passenger endpoints ----------

    private static SmartBusDbContext Route654Database()
    {
        var context = new SmartBusDbContext(new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var route = new Route
        {
            RouteId = "ROUTE-654", RouteNumber = "654", Origin = "Kandy", Destination = "Digana",
            TotalDistanceKm = 16.64m, EstimatedDurationMin = 53
        };
        foreach (var stop in Route654Stops()) route.Stops.Add(stop);
        context.Routes.Add(route);
        context.Buses.Add(new Bus { BusId = "BUS-654-01", RegistrationNumber = "DEMO-6541", CurrentRouteId = "ROUTE-654" });
        context.Schedules.Add(new Schedule
        {
            Id = 1, RouteId = "ROUTE-654", BusId = "BUS-654-01", Status = "Active", CurrentStopSequence = 3,
            DepartureTime = new TimeSpan(7, 0, 0), ArrivalTime = new TimeSpan(8, 0, 0)
        });
        var third = route.Stops.First(s => s.SequenceOrder == 3);
        context.GpsLocations.Add(new GpsLocation
        {
            BusId = "BUS-654-01", Latitude = third.Latitude, Longitude = third.Longitude, SpeedKmh = 30, RecordedAtUtc = DateTime.UtcNow
        });
        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task BusLiveTracking_Route654_ReportsModelEstimates()
    {
        using var db = Route654Database();

        var result = await PassengerTransitEndpoints.GetBusLiveTracking("BUS-654-01", db, LoadModel());

        var detail = Assert.IsType<Ok<PassengerBusLiveDetailDto>>(result).Value!;
        var upcoming = detail.StopProgression.Where(s => s.Status == "Upcoming").ToList();
        Assert.NotEmpty(upcoming);
        Assert.All(upcoming, s => Assert.Equal("model", s.EtaSource));
        Assert.All(upcoming, s => Assert.True(s.EstimatedEtaMinutes >= 1));
    }

    [Fact]
    public async Task BusLiveTracking_ModelUnavailable_StillReportsTimetableEstimates()
    {
        using var db = Route654Database();

        var result = await PassengerTransitEndpoints.GetBusLiveTracking("BUS-654-01", db, LoadModel(enabled: "false"));

        var detail = Assert.IsType<Ok<PassengerBusLiveDetailDto>>(result).Value!;
        var upcoming = detail.StopProgression.Where(s => s.Status == "Upcoming").ToList();
        Assert.NotEmpty(upcoming);
        Assert.All(upcoming, s => Assert.Equal("timetable", s.EtaSource));
        Assert.All(upcoming, s => Assert.NotNull(s.EstimatedEtaMinutes));
    }

    [Fact]
    public async Task StationArrivals_Route654_ReportsModelEstimate()
    {
        using var db = Route654Database();

        var result = await PassengerTransitEndpoints.GetStationArrivals("STOP-654-08", db, LoadModel());

        var board = Assert.IsType<Ok<PassengerStationArrivalBoardDto>>(result).Value!;
        var live = Assert.Single(board.Arrivals, a => a.IsLiveTracked);
        Assert.Equal("model", live.EtaSource);
        Assert.True(live.EstimatedEtaMinutes >= 1);
    }

    [Fact]
    public async Task FindRoutes_Route654_ReportsModelEstimate()
    {
        using var db = Route654Database();

        var result = await PassengerTransitEndpoints.FindRoutes(db, LoadModel(), originQuery: "Tennekumbura Bridge", destinationQuery: "Digana");

        var plan = Assert.IsType<Ok<JourneyPlanResponseDto>>(result).Value!;
        var bus = Assert.Single(plan.Options[0].ActiveBuses);
        Assert.Equal("model", bus.EtaSource);
    }
}
