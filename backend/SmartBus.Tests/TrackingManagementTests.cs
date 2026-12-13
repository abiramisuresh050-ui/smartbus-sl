using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Common;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Tracking.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class TrackingManagementTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed Route 100 with stops
        var route100 = new Route
        {
            RouteId = "ROUTE-100",
            RouteNumber = "100",
            Origin = "Panadura",
            Destination = "Colombo Fort",
            TotalDistanceKm = 28.5m,
            EstimatedDurationMin = 75,
            CreatedAtUtc = DateTime.UtcNow
        };

        route100.Stops.Add(new Stop
        {
            StopId = "STOP-100-01",
            RouteId = "ROUTE-100",
            Name = "Panadura Clock Tower",
            Latitude = 6.7132m,
            Longitude = 79.9074m,
            SequenceOrder = 1
        });

        route100.Stops.Add(new Stop
        {
            StopId = "STOP-100-02",
            RouteId = "ROUTE-100",
            Name = "Moratuwa Junction",
            Latitude = 6.7735m,
            Longitude = 79.8826m,
            SequenceOrder = 2
        });

        context.Routes.Add(route100);

        // Seed Buses
        var bus1 = new Bus
        {
            BusId = "BUS-100-01",
            RegistrationNumber = "ND-1001",
            Capacity = 54,
            Model = "Ashok Leyland",
            IsActive = true,
            CurrentRouteId = "ROUTE-100",
            CreatedAtUtc = DateTime.UtcNow
        };

        var bus2 = new Bus
        {
            BusId = "BUS-100-02",
            RegistrationNumber = "ND-1002",
            Capacity = 45,
            Model = "Isuzu Journey",
            IsActive = true,
            CurrentRouteId = "ROUTE-100",
            CreatedAtUtc = DateTime.UtcNow
        };

        var busOffline = new Bus
        {
            BusId = "BUS-OFFLINE-01",
            RegistrationNumber = "ND-9999",
            Capacity = 50,
            Model = "Tata",
            IsActive = false,
            CurrentRouteId = null,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Buses.AddRange(bus1, bus2, busOffline);

        // Seed Driver for BUS-100-01
        context.Drivers.Add(new Driver
        {
            Id = 1,
            DriverNumber = "DRV-100-01",
            FullName = "Sunil Perera",
            NicNumber = "198012345678",
            LicenseNumber = "B-1001234",
            ContactNumber = "0771112233",
            IsActive = true,
            AssignedBusId = "BUS-100-01",
            CreatedAtUtc = DateTime.UtcNow
        });

        // Seed recent GPS for BUS-100-01 (Speed 42 km/h -> Moving)
        context.GpsLocations.Add(new GpsLocation
        {
            LocationId = 1,
            BusId = "BUS-100-01",
            Latitude = 6.7500m,
            Longitude = 79.8900m,
            SpeedKmh = 42.0m,
            RecordedAtUtc = DateTime.UtcNow.AddSeconds(-10)
        });

        // Seed recent GPS for BUS-100-02 (Speed 0 km/h -> Stationary)
        context.GpsLocations.Add(new GpsLocation
        {
            LocationId = 2,
            BusId = "BUS-100-02",
            Latitude = 6.7132m,
            Longitude = 79.9074m,
            SpeedKmh = 0m,
            RecordedAtUtc = DateTime.UtcNow.AddSeconds(-30)
        });

        // Seed Occupancy for BUS-100-01 (27 / 54 = 50% -> Medium)
        context.OccupancyLogs.Add(new OccupancyLog
        {
            LogId = 1,
            BusId = "BUS-100-01",
            CurrentOccupancy = 27,
            OccupancyRate = 50.0m,
            CrowdLevel = "Moderate",
            RecordedAtUtc = DateTime.UtcNow.AddSeconds(-10)
        });

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task GetLiveFleetTelemetry_ReturnsAllBusesWithCorrectStatus()
    {
        using var db = CreateDbContext();

        var result = await AdminTrackingEndpoints.GetLiveFleetTelemetry(db);

        var okResult = Assert.IsType<Ok<List<LiveBusTelemetryDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(3, okResult.Value.Count);

        var bus1 = okResult.Value.First(b => b.BusId == "BUS-100-01");
        Assert.Equal("Moving", bus1.TelemetryStatus);
        Assert.True(bus1.IsMoving);
        Assert.Equal(42.0m, bus1.SpeedKmh);
        Assert.Equal(27, bus1.CurrentOccupancy);
        Assert.Equal(50.0m, bus1.OccupancyRate);
        Assert.Equal("Moderate", bus1.CrowdLevel);
        Assert.Equal("Sunil Perera", bus1.AssignedDriverName);
        Assert.Equal("ROUTE-100", bus1.CurrentRouteId);

        var bus2 = okResult.Value.First(b => b.BusId == "BUS-100-02");
        Assert.Equal("Stationary", bus2.TelemetryStatus);
        Assert.False(bus2.IsMoving);

        var busOffline = okResult.Value.First(b => b.BusId == "BUS-OFFLINE-01");
        Assert.Equal("Offline", busOffline.TelemetryStatus);
    }

    [Fact]
    public async Task GetLiveFleetTelemetry_FilterByRoute_ReturnsMatchingOnly()
    {
        using var db = CreateDbContext();

        var result = await AdminTrackingEndpoints.GetLiveFleetTelemetry(db, routeId: "ROUTE-100");

        var okResult = Assert.IsType<Ok<List<LiveBusTelemetryDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Count);
        Assert.All(okResult.Value, b => Assert.Equal("ROUTE-100", b.CurrentRouteId));
    }

    [Fact]
    public async Task GetLiveFleetTelemetry_SearchQuery_MatchesRegistrationOrRoute()
    {
        using var db = CreateDbContext();

        var result = await AdminTrackingEndpoints.GetLiveFleetTelemetry(db, search: "ND-1001");

        var okResult = Assert.IsType<Ok<List<LiveBusTelemetryDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("BUS-100-01", okResult.Value[0].BusId);
    }

    [Fact]
    public async Task GetCorridorMapOverlays_ReturnsRoutesWithOrderedStops()
    {
        using var db = CreateDbContext();

        var result = await AdminTrackingEndpoints.GetCorridorMapOverlays(db);

        var okResult = Assert.IsType<Ok<List<RouteCorridorMapDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);

        var route = okResult.Value[0];
        Assert.Equal("ROUTE-100", route.RouteId);
        Assert.Equal(2, route.Stops.Count);
        Assert.Equal(1, route.Stops[0].SequenceOrder);
        Assert.Equal("Panadura Clock Tower", route.Stops[0].Name);
        Assert.Equal(2, route.Stops[1].SequenceOrder);
    }

    [Fact]
    public async Task GetBusGpsHistory_ExistingBus_ReturnsBreadcrumbsChronologically()
    {
        using var db = CreateDbContext();

        // Add older breadcrumb to BUS-100-01
        db.GpsLocations.Add(new GpsLocation
        {
            BusId = "BUS-100-01",
            Latitude = 6.7400m,
            Longitude = 79.8950m,
            SpeedKmh = 38.0m,
            RecordedAtUtc = DateTime.UtcNow.AddSeconds(-60)
        });
        db.SaveChanges();

        var result = await AdminTrackingEndpoints.GetBusGpsHistory("BUS-100-01", db);

        var okResult = Assert.IsType<Ok<List<BusGpsBreadcrumbDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Count);

        // First point should be older
        Assert.True(okResult.Value[0].RecordedAtUtc <= okResult.Value[1].RecordedAtUtc);
    }

    [Fact]
    public async Task GetBusGpsHistory_EmptyBusId_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var result = await AdminTrackingEndpoints.GetBusGpsHistory("", db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task IngestGpsPing_ValidPing_RecordsGpsAndUpdatesOccupancy()
    {
        using var db = CreateDbContext();

        var request = new IngestGpsPingRequest
        {
            BusId = "BUS-100-02",
            Latitude = 6.7350m,
            Longitude = 79.8920m,
            SpeedKmh = 35.5m,
            CurrentOccupancy = 40 // 40 / 45 = 88.9% -> High
        };

        var result = await AdminTrackingEndpoints.IngestGpsPing(request, db);

        var okResult = Assert.IsType<Ok<LiveBusTelemetryDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("BUS-100-02", okResult.Value.BusId);
        Assert.Equal(6.7350m, okResult.Value.Latitude);
        Assert.Equal(79.8920m, okResult.Value.Longitude);
        Assert.Equal(35.5m, okResult.Value.SpeedKmh);
        Assert.Equal("Moving", okResult.Value.TelemetryStatus);
        Assert.Equal(40, okResult.Value.CurrentOccupancy);
        Assert.Equal(88.9m, okResult.Value.OccupancyRate);
        Assert.Equal("Crowded", okResult.Value.CrowdLevel);

        // Verify in DB
        var latestGps = await db.GpsLocations
            .OrderByDescending(g => g.RecordedAtUtc)
            .FirstOrDefaultAsync(g => g.BusId == "BUS-100-02");
        Assert.NotNull(latestGps);
        Assert.Equal(35.5m, latestGps.SpeedKmh);
    }

    [Fact]
    public async Task IngestGpsPing_NonExistentBus_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new IngestGpsPingRequest
        {
            BusId = "BUS-NON-EXISTENT",
            Latitude = 6.7m,
            Longitude = 79.8m,
            SpeedKmh = 30m
        };

        var result = await AdminTrackingEndpoints.IngestGpsPing(request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task IngestGpsPing_InvalidCoordinates_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var request = new IngestGpsPingRequest
        {
            BusId = "BUS-100-01",
            Latitude = 95.0m, // Invalid (> 90)
            Longitude = 79.8m,
            SpeedKmh = 30m
        };

        var result = await AdminTrackingEndpoints.IngestGpsPing(request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    private sealed class FakeRoadPaths(int pointsPerLeg) : IRoadPathProvider
    {
        public Task<IReadOnlyList<IReadOnlyList<double[]>>> GetSegmentsAsync(IReadOnlyList<Stop> orderedStops) =>
            Task.FromResult<IReadOnlyList<IReadOnlyList<double[]>>>(orderedStops.Skip(1)
                .Select(s => (IReadOnlyList<double[]>)Enumerable.Range(0, pointsPerLeg).Select(_ => RoadPaths.Point(s)).ToList())
                .ToList());
    }

    [Theory]
    [InlineData(2, false)] // straight fallback: each leg is only its two stops
    [InlineData(5, true)]
    public async Task GetCorridorMapOverlays_SaysWhetherThePathFollowsTheRoad(int pointsPerLeg, bool expected)
    {
        using var db = CreateDbContext();

        var result = await AdminTrackingEndpoints.GetCorridorMapOverlays(db, new FakeRoadPaths(pointsPerLeg));

        var ok = Assert.IsType<Ok<List<RouteCorridorMapDto>>>(result);
        Assert.All(ok.Value!, corridor => Assert.Equal(expected, corridor.IsRoadPath));
    }
}
