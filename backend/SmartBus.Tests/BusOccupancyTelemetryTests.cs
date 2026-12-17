using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Common;
using SmartBus.Application.Features.Telemetry.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class BusOccupancyTelemetryTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        var route = new Route
        {
            RouteId = "ROUTE-750",
            RouteNumber = "750",
            Origin = "Jaffna",
            Destination = "Point Pedro",
            TotalDistanceKm = 34.0m,
            EstimatedDurationMin = 65
        };
        context.Routes.Add(route);

        context.Buses.AddRange(
            new Bus
            {
                BusId = "BUS-750-01",
                RegistrationNumber = "NP-ND-4521",
                Capacity = 50,
                Model = "Ashok Leyland Viking",
                IsActive = true,
                CurrentRouteId = "ROUTE-750",
                CreatedAtUtc = DateTime.UtcNow
            },
            new Bus
            {
                BusId = "BUS-750-02",
                RegistrationNumber = "NP-WP-8932",
                Capacity = 54,
                Model = "Tata LP 1512",
                IsActive = true,
                CurrentRouteId = "ROUTE-750",
                CreatedAtUtc = DateTime.UtcNow
            }
        );

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task IngestOccupancyTelemetry_ValidIncrementalDelta_CalculatesCorrectOccupancyAndCrowd()
    {
        using var db = CreateDbContext();

        var request = new BusOccupancyTelemetryRequest
        {
            InDelta = 12,
            OutDelta = 2
        };

        var result = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01", request, db);
        var okResult = Assert.IsType<Ok<BusOccupancyTelemetryDto>>(result);

        Assert.Equal("BUS-750-01", okResult.Value.BusId);
        Assert.Equal(10, okResult.Value.CurrentOccupancy);
        Assert.Equal(50, okResult.Value.Capacity);
        Assert.Equal(40, okResult.Value.SeatsAvailable);
        Assert.Equal(20.0m, okResult.Value.OccupancyRate);
        Assert.Equal("Low", okResult.Value.CrowdLevel);

        // Verify persisted log
        var savedLog = await db.OccupancyLogs.FirstOrDefaultAsync(o => o.BusId == "BUS-750-01");
        Assert.NotNull(savedLog);
        Assert.Equal(10, savedLog.CurrentOccupancy);
        Assert.Equal("Low", savedLog.CrowdLevel);
    }

    [Fact]
    public async Task IngestOccupancyTelemetry_NegativeDifference_ClampsOccupancyAtZero()
    {
        using var db = CreateDbContext();

        // Excessive exits when initial bus occupancy is 0
        var request = new BusOccupancyTelemetryRequest
        {
            InDelta = 2,
            OutDelta = 15
        };

        var result = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01", request, db);
        var okResult = Assert.IsType<Ok<BusOccupancyTelemetryDto>>(result);

        // Clamped at 0
        Assert.Equal(0, okResult.Value.CurrentOccupancy);
        Assert.Equal(0.0m, okResult.Value.OccupancyRate);
        Assert.Equal("Low", okResult.Value.CrowdLevel);
        Assert.Equal(50, okResult.Value.SeatsAvailable);
    }

    [Fact]
    public async Task IngestOccupancyTelemetry_ExceedsMaxCapacity_ClampsAtLicensedThreshold()
    {
        using var db = CreateDbContext();

        // 150 passengers on a 50 capacity bus
        var request = new BusOccupancyTelemetryRequest
        {
            CurrentOccupancy = 150
        };

        var result = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01", request, db);
        var okResult = Assert.IsType<Ok<BusOccupancyTelemetryDto>>(result);

        // 50 capacity * 1.3 = 65 max licensed capacity
        Assert.Equal(65, okResult.Value.CurrentOccupancy);
        Assert.Equal(130.0m, okResult.Value.OccupancyRate);
        Assert.Equal("Crowded", okResult.Value.CrowdLevel);
        Assert.Equal(0, okResult.Value.SeatsAvailable);
    }

    [Fact]
    public async Task IngestOccupancyTelemetry_HysteresisClassification_LowToModerateAndBack()
    {
        using var db = CreateDbContext();

        // 1. Initial 20 passengers -> 40% -> Low
        var res1 = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 20 }, db);
        Assert.Equal("Low", Assert.IsType<Ok<BusOccupancyTelemetryDto>>(res1).Value.CrowdLevel);

        // 2. Crosses 50% threshold: 25 passengers (50.0%) -> transitions to Moderate
        var res2 = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 25 }, db);
        Assert.Equal("Moderate", Assert.IsType<Ok<BusOccupancyTelemetryDto>>(res2).Value.CrowdLevel);

        // 3. Fluctuation: drops to 24 passengers (48.0%).
        // With 3% margin, Moderate requires falling below (50 - 3) = 47% to return to Low.
        // At 48%, it must STAY Moderate (no flapping)!
        var res3 = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 24 }, db);
        Assert.Equal("Moderate", Assert.IsType<Ok<BusOccupancyTelemetryDto>>(res3).Value.CrowdLevel);

        // 4. Drops to 23 passengers (46.0%). 46% < 47%, transitions down to Low.
        var res4 = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 23 }, db);
        Assert.Equal("Low", Assert.IsType<Ok<BusOccupancyTelemetryDto>>(res4).Value.CrowdLevel);
    }

    [Fact]
    public async Task IngestOccupancyTelemetry_HysteresisClassification_ModerateToCrowdedAndBack()
    {
        using var db = CreateDbContext();

        // 1. Moderate base: 30 passengers (60%)
        await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 30 }, db);

        // 2. Escalates to Crowded: 43 passengers (86%) >= 85% -> Crowded
        var res1 = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 43 }, db);
        Assert.Equal("Crowded", Assert.IsType<Ok<BusOccupancyTelemetryDto>>(res1).Value.CrowdLevel);

        // 3. Fluctuation: drops to 42 passengers (84%).
        // Crowded requires falling below (85 - 3) = 82% to return to Moderate.
        // At 84%, it must STAY Crowded!
        var res2 = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 42 }, db);
        Assert.Equal("Crowded", Assert.IsType<Ok<BusOccupancyTelemetryDto>>(res2).Value.CrowdLevel);

        // 4. Drops to 40 passengers (80.0%). 80% < 82%, transitions down to Moderate.
        var res3 = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 40 }, db);
        Assert.Equal("Moderate", Assert.IsType<Ok<BusOccupancyTelemetryDto>>(res3).Value.CrowdLevel);
    }

    [Fact]
    public async Task GetLatestBusOccupancy_ReturnsCurrentState()
    {
        using var db = CreateDbContext();

        // Ingest state
        await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 18 }, db);

        var result = await BusTelemetryEndpoints.GetLatestBusOccupancy("BUS-750-01", db);
        var okResult = Assert.IsType<Ok<BusOccupancyTelemetryDto>>(result);

        Assert.Equal("BUS-750-01", okResult.Value.BusId);
        Assert.Equal(18, okResult.Value.CurrentOccupancy);
        Assert.Equal(50, okResult.Value.Capacity);
        Assert.Equal(32, okResult.Value.SeatsAvailable);
        Assert.Equal(36.0m, okResult.Value.OccupancyRate);
        Assert.Equal("Low", okResult.Value.CrowdLevel);
    }

    [Fact]
    public async Task IngestLocationTelemetry_StoresGpsBreadcrumb()
    {
        using var db = CreateDbContext();

        var request = new BusLocationTelemetryRequest
        {
            Latitude = 9.6615m,
            Longitude = 80.0255m,
            SpeedKmh = 38.5m
        };

        var result = await BusTelemetryEndpoints.IngestLocationTelemetry("BUS-750-01", request, db);
        var okResult = Assert.IsType<Ok<BusLocationTelemetryDto>>(result);

        Assert.Equal("BUS-750-01", okResult.Value.BusId);
        Assert.Equal(9.6615m, okResult.Value.Latitude);
        Assert.Equal(80.0255m, okResult.Value.Longitude);
        Assert.Equal(38.5m, okResult.Value.SpeedKmh);
        Assert.True(okResult.Value.IsMoving);

        // Verify in DB
        var savedGps = await db.GpsLocations.FirstOrDefaultAsync(g => g.BusId == "BUS-750-01");
        Assert.NotNull(savedGps);
        Assert.Equal(9.6615m, savedGps.Latitude);
    }

    [Fact]
    public async Task ResetBusOccupancy_ZerosOutOccupancyAndLogsReset()
    {
        using var db = CreateDbContext();

        // Set occupancy to 35
        await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-750-01",
            new BusOccupancyTelemetryRequest { CurrentOccupancy = 35 }, db);

        // Reset at terminal
        var result = await BusTelemetryEndpoints.ResetBusOccupancy("BUS-750-01", db);
        var okResult = Assert.IsType<Ok<BusOccupancyTelemetryDto>>(result);

        Assert.Equal(0, okResult.Value.CurrentOccupancy);
        Assert.Equal(0.0m, okResult.Value.OccupancyRate);
        Assert.Equal("Low", okResult.Value.CrowdLevel);
        Assert.Equal(50, okResult.Value.SeatsAvailable);
        Assert.True(okResult.Value.TerminalReset);

        // Verify latest log in DB is 0
        var latestLog = await db.OccupancyLogs
            .Where(o => o.BusId == "BUS-750-01")
            .OrderByDescending(o => o.RecordedAtUtc)
            .FirstOrDefaultAsync();

        Assert.NotNull(latestLog);
        Assert.Equal(0, latestLog.CurrentOccupancy);
        Assert.Equal("Low", latestLog.CrowdLevel);
    }

    [Fact]
    public async Task IngestOccupancyTelemetry_NonExistentBus_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new BusOccupancyTelemetryRequest { CurrentOccupancy = 10 };
        var result = await BusTelemetryEndpoints.IngestOccupancyTelemetry("BUS-NONEXISTENT", request, db);

        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        var statusResult = (IStatusCodeHttpResult)result;
        Assert.Equal(404, statusResult.StatusCode);
    }

    // The edge program sends "+00:00", which .NET reads as a local time.
    private static DateTime EdgeTimestamp() =>
        System.Text.Json.JsonSerializer.Deserialize<DateTime>("\"2026-12-12T10:00:00+00:00\"");

    [Fact]
    public async Task IngestOccupancyTelemetry_EdgeTimestampWithOffset_IsStoredAsUtc()
    {
        using var db = CreateDbContext();

        await BusTelemetryEndpoints.IngestOccupancyTelemetry(
            "BUS-750-01", new BusOccupancyTelemetryRequest { InDelta = 1, TimestampUtc = EdgeTimestamp() }, db);

        var log = await db.OccupancyLogs.SingleAsync();
        Assert.Equal(new DateTime(2026, 12, 12, 10, 0, 0), log.RecordedAtUtc);
    }

    [Fact]
    public async Task IngestLocationTelemetry_EdgeTimestampWithOffset_IsStoredAsUtc()
    {
        using var db = CreateDbContext();

        await BusTelemetryEndpoints.IngestLocationTelemetry(
            "BUS-750-01", new BusLocationTelemetryRequest { Latitude = 9.6615m, Longitude = 80.0255m, TimestampUtc = EdgeTimestamp() }, db);

        var gps = await db.GpsLocations.SingleAsync();
        Assert.Equal(new DateTime(2026, 12, 12, 10, 0, 0), gps.RecordedAtUtc);
    }

    [Fact]
    public async Task IngestOccupancyTelemetry_MarksTheBusAsUpdatedByTheCamera()
    {
        using var db = CreateDbContext();
        var tracker = new EdgeActivityTracker();

        await BusTelemetryEndpoints.IngestOccupancyTelemetry(
            "BUS-750-01", new BusOccupancyTelemetryRequest { InCount = 3, OutCount = 1 }, db, tracker);

        Assert.Equal(new[] { "BUS-750-01" }, tracker.GetActiveBusIds());
    }

    [Fact]
    public async Task IngestLocationTelemetry_MarksTheBusAsUpdatedByTheCamera()
    {
        using var db = CreateDbContext();
        var tracker = new EdgeActivityTracker();

        await BusTelemetryEndpoints.IngestLocationTelemetry(
            "BUS-750-02", new BusLocationTelemetryRequest { Latitude = 9.66m, Longitude = 80.02m, SpeedKmh = 20m }, db, tracker);

        Assert.Equal(new[] { "BUS-750-02" }, tracker.GetActiveBusIds());
    }
}
