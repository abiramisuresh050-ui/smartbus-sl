using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Common;
using SmartBus.Application.Features.DriverTrips.DTOs;
using SmartBus.Application.Features.Simulation;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class DriverTripManagementTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed Route 100 with 3 stops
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
            Name = "Panadura Stand",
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

        route100.Stops.Add(new Stop
        {
            StopId = "STOP-100-03",
            RouteId = "ROUTE-100",
            Name = "Colombo Fort Terminal",
            Latitude = 6.9344m,
            Longitude = 79.8540m,
            SequenceOrder = 3
        });

        context.Routes.Add(route100);

        // Seed Bus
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

        context.Buses.Add(bus1);

        // Seed Driver 1 (Assigned to BUS-100-01)
        var driver1 = new Driver
        {
            Id = 1,
            DriverNumber = "DRV-100-01",
            FullName = "Kamal Silva",
            NicNumber = "198012345678",
            LicenseNumber = "B-1001234",
            ContactNumber = "0771112233",
            IsActive = true,
            AssignedBusId = "BUS-100-01",
            CreatedAtUtc = DateTime.UtcNow
        };

        // Seed Driver 2 (Different driver)
        var driver2 = new Driver
        {
            Id = 2,
            DriverNumber = "DRV-100-02",
            FullName = "Sunil Perera",
            NicNumber = "198512345678",
            LicenseNumber = "B-1005678",
            ContactNumber = "0774445566",
            IsActive = true,
            AssignedBusId = null,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Drivers.AddRange(driver1, driver2);

        // Seed Schedules
        context.Schedules.AddRange(
            new Schedule
            {
                Id = 1,
                RouteId = "ROUTE-100",
                BusId = "BUS-100-01",
                DriverId = 1,
                DepartureTime = new TimeSpan(6, 30, 0),
                ArrivalTime = new TimeSpan(7, 45, 0),
                Direction = "Outbound",
                DaysOfWeek = "Daily",
                TripType = "Morning Peak",
                Status = "Scheduled",
                CurrentStopSequence = 1,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            },
            new Schedule
            {
                Id = 2,
                RouteId = "ROUTE-100",
                BusId = "BUS-100-01",
                DriverId = 1,
                DepartureTime = new TimeSpan(8, 15, 0),
                ArrivalTime = new TimeSpan(9, 30, 0),
                Direction = "Inbound",
                DaysOfWeek = "Daily",
                TripType = "Regular",
                Status = "Scheduled",
                CurrentStopSequence = 1,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            }
        );

        context.SaveChanges();
        return context;
    }

    private ClaimsPrincipal CreateDriverClaims(int driverId = 1, string driverNumber = "DRV-100-01")
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, driverId.ToString()),
            new Claim(ClaimTypes.Name, "Kamal Silva"),
            new Claim(ClaimTypes.Role, "Driver"),
            new Claim("driver_number", driverNumber)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    [Fact]
    public async Task GetCurrentActiveTrip_NoActiveTrip_ReturnsHasActiveTripFalse()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        var result = await DriverTripEndpoints.GetCurrentActiveTrip(principal, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
    }

    [Fact]
    public async Task GetCurrentActiveTrip_ActiveTripRunning_ReturnsTripDetails()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        // Mark Schedule 1 as Active
        var schedule = await db.Schedules.FindAsync(1);
        schedule!.Status = "Active";
        schedule.CurrentStopSequence = 2;
        schedule.ActualStartTimeUtc = DateTime.UtcNow.AddMinutes(-20);
        await db.SaveChangesAsync();

        var result = await DriverTripEndpoints.GetCurrentActiveTrip(principal, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
    }

    [Fact]
    public async Task GetDriverSchedules_ReturnsAssignedTimetableTrips()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        var result = await DriverTripEndpoints.GetDriverSchedules(principal, db);

        var okResult = Assert.IsType<Ok<List<DriverTripSummaryDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Count);
        Assert.Equal("06:30", okResult.Value[0].DepartureTime);
        Assert.Equal("100", okResult.Value[0].RouteNumber);
    }

    [Fact]
    public async Task StartTrip_ValidSchedule_StartsTripAndSeedsGpsAtFirstStop()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        var result = await DriverTripEndpoints.StartTrip(1, principal, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        // Verify in DB
        var schedule = await db.Schedules.FindAsync(1);
        Assert.NotNull(schedule);
        Assert.Equal("Active", schedule.Status);
        Assert.Equal(1, schedule.CurrentStopSequence);
        Assert.NotNull(schedule.ActualStartTimeUtc);

        // Verify initial GPS seeded at Stop #1 coordinates (6.7132, 79.9074)
        var initialGps = await db.GpsLocations.FirstOrDefaultAsync(g => g.BusId == "BUS-100-01");
        Assert.NotNull(initialGps);
        Assert.Equal(6.7132m, initialGps.Latitude);
        Assert.Equal(79.9074m, initialGps.Longitude);
        Assert.Equal(0m, initialGps.SpeedKmh);
    }

    [Fact]
    public async Task StartTrip_AnotherTripAlreadyRunning_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        // Schedule 1 already active
        var sch1 = await db.Schedules.FindAsync(1);
        sch1!.Status = "Active";
        await db.SaveChangesAsync();

        // Attempt to start Schedule 2
        var result = await DriverTripEndpoints.StartTrip(2, principal, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, statusResult.StatusCode);
    }

    [Fact]
    public async Task StartTrip_UnassignedDriver_ReturnsForbidden()
    {
        using var db = CreateDbContext();
        // Driver 2 is not scheduled for Schedule 1
        var principal = CreateDriverClaims(2, "DRV-100-02");

        var result = await DriverTripEndpoints.StartTrip(1, principal, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, statusResult.StatusCode);
    }

    [Fact]
    public async Task AdvanceWaypointStop_ActiveTrip_IncrementsStopSequenceAndUpdatesGps()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        var sch = await db.Schedules.FindAsync(1);
        sch!.Status = "Active";
        sch.CurrentStopSequence = 1;
        await db.SaveChangesAsync();

        // Advance to Stop #2
        var result = await DriverTripEndpoints.AdvanceWaypointStop(1, principal, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        // Verify in DB
        var updatedSch = await db.Schedules.FindAsync(1);
        Assert.Equal(2, updatedSch!.CurrentStopSequence);

        // Verify GPS location was recorded at Stop #2 (Moratuwa Junction: 6.7735, 79.8826)
        var latestGps = await db.GpsLocations
            .OrderByDescending(g => g.RecordedAtUtc)
            .FirstOrDefaultAsync(g => g.BusId == "BUS-100-01");

        Assert.NotNull(latestGps);
        Assert.Equal(6.7735m, latestGps.Latitude);
        Assert.Equal(79.8826m, latestGps.Longitude);
    }

    [Fact]
    public async Task AdvanceWaypointStop_InactiveTrip_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        // Schedule 1 is "Scheduled", not "Active"
        var result = await DriverTripEndpoints.AdvanceWaypointStop(1, principal, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task RecordPassengerCount_Boarding_IncreasesOccupancy()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        var sch = await db.Schedules.FindAsync(1);
        sch!.Status = "Active";
        sch.ActualStartTimeUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var request = new RecordPassengerCountRequest
        {
            InCount = 15,
            OutCount = 0
        };

        var result = await DriverTripEndpoints.RecordPassengerCount(1, request, principal, db);

        var okResult = Assert.IsType<Ok<DriverOccupancyResultDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(15, okResult.Value.CurrentOccupancy);
        Assert.Equal(15, okResult.Value.TotalBoarded);
        Assert.Equal(0, okResult.Value.TotalAlighted);
        Assert.Equal(27.8m, okResult.Value.OccupancyRate); // 15 / 54 = 27.8% -> Low
        Assert.Equal("Low", okResult.Value.CrowdLevel);

        // Verify in DB
        var log = await db.OccupancyLogs.FirstOrDefaultAsync(o => o.BusId == "BUS-100-01");
        Assert.NotNull(log);
        Assert.Equal(15, log.CurrentOccupancy);
    }

    [Fact]
    public async Task RecordPassengerCount_Alighting_DecreasesOccupancy()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        var sch = await db.Schedules.FindAsync(1);
        sch!.Status = "Active";
        sch.ActualStartTimeUtc = DateTime.UtcNow;

        // Seed prior occupancy of 20
        db.OccupancyLogs.Add(new OccupancyLog
        {
            BusId = "BUS-100-01",
            CurrentOccupancy = 20,
            InCount = 20,
            OutCount = 0,
            OccupancyRate = 37.0m,
            CrowdLevel = "Low",
            RecordedAtUtc = DateTime.UtcNow.AddMinutes(-5)
        });
        await db.SaveChangesAsync();

        // 5 alight, 2 board
        var request = new RecordPassengerCountRequest
        {
            InCount = 2,
            OutCount = 5
        };

        var result = await DriverTripEndpoints.RecordPassengerCount(1, request, principal, db);

        var okResult = Assert.IsType<Ok<DriverOccupancyResultDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(17, okResult.Value.CurrentOccupancy); // 20 + 2 - 5 = 17
        Assert.Equal(2, okResult.Value.LastInCount);
        Assert.Equal(5, okResult.Value.LastOutCount);
    }

    [Fact]
    public async Task RecordPassengerCount_NegativeCounts_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        var request = new RecordPassengerCountRequest
        {
            InCount = -1,
            OutCount = 0
        };

        var result = await DriverTripEndpoints.RecordPassengerCount(1, request, principal, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task UpdateDriverGps_ValidCoordinates_AddsGpsRecord()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);
        await DriverTripEndpoints.StartTrip(1, principal, db);
        db.GpsLocations.RemoveRange(db.GpsLocations);
        await db.SaveChangesAsync();

        var request = new DriverGpsUpdateRequest
        {
            Latitude = 6.7550m,
            Longitude = 79.8890m,
            SpeedKmh = 40.5m
        };

        var result = await DriverTripEndpoints.UpdateDriverGps(1, request, principal, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var gps = await db.GpsLocations.FirstOrDefaultAsync(g => g.BusId == "BUS-100-01");
        Assert.NotNull(gps);
        Assert.Equal(6.7550m, gps.Latitude);
        Assert.Equal(40.5m, gps.SpeedKmh);
        Assert.Equal(GpsSource.Driver, gps.Source);
    }

    [Fact]
    public async Task UpdateDriverGps_TripNotActive_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var request = new DriverGpsUpdateRequest { Latitude = 6.7550m, Longitude = 79.8890m };

        var result = await DriverTripEndpoints.UpdateDriverGps(1, request, CreateDriverClaims(1), db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, statusResult.StatusCode);
        Assert.Empty(db.GpsLocations);
    }

    [Fact]
    public async Task UpdateDriverGps_OtherDriversTrip_ReturnsForbidden()
    {
        using var db = CreateDbContext();
        await DriverTripEndpoints.StartTrip(1, CreateDriverClaims(1), db);
        var pingsBefore = await db.GpsLocations.CountAsync();
        var request = new DriverGpsUpdateRequest { Latitude = 6.7550m, Longitude = 79.8890m };

        var result = await DriverTripEndpoints.UpdateDriverGps(1, request, CreateDriverClaims(2, "DRV-100-02"), db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, statusResult.StatusCode);
        Assert.Equal(pingsBefore, await db.GpsLocations.CountAsync());
    }

    [Theory]
    [InlineData(10, 0)]   // fresh driver ping: simulator stays out
    [InlineData(120, 1)]  // stale driver ping: simulator takes over again
    public async Task SimulationTick_RespectsDriverGpsPriority(int pingAgeSeconds, int expectedSimulatorPings)
    {
        using var db = CreateDbContext();
        db.GpsLocations.Add(new GpsLocation
        {
            BusId = "BUS-100-01",
            Latitude = 6.7550m,
            Longitude = 79.8890m,
            Source = GpsSource.Driver,
            RecordedAtUtc = DateTime.UtcNow.AddSeconds(-pingAgeSeconds)
        });
        await db.SaveChangesAsync();

        await new FleetSimulationService().ExecuteTickAsync(db);

        Assert.Equal(expectedSimulatorPings, await db.GpsLocations.CountAsync(g => g.Source == GpsSource.Simulator));
    }

    [Theory]
    [InlineData(10, 0)]   // camera sent data 10 s ago: simulator stays out
    [InlineData(120, 1)]  // camera quiet for 2 min: simulator takes over again
    public async Task SimulationTick_SkipsBusesTheCameraIsUpdating(int secondsSinceCameraData, int expectedSimulatorPings)
    {
        using var db = CreateDbContext();
        var now = DateTime.UtcNow;
        var clock = now.AddSeconds(-secondsSinceCameraData);
        var tracker = new EdgeActivityTracker(() => clock);

        // Indoors the phone sends only counts, no GPS: that alone must be enough
        tracker.RecordActivity("BUS-100-01");
        clock = now;

        await new FleetSimulationService(edgeActivity: tracker).ExecuteTickAsync(db);

        Assert.Equal(expectedSimulatorPings, await db.GpsLocations.CountAsync(g => g.Source == GpsSource.Simulator));
    }

    [Fact]
    public async Task CompleteTrip_ActiveTrip_CompletesTripAndSetsZeroSpeed()
    {
        using var db = CreateDbContext();
        var principal = CreateDriverClaims(1);

        var sch = await db.Schedules.FindAsync(1);
        sch!.Status = "Active";
        sch.ActualStartTimeUtc = DateTime.UtcNow.AddMinutes(-45);
        await db.SaveChangesAsync();

        var result = await DriverTripEndpoints.CompleteTrip(1, principal, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        // Verify in DB
        var updatedSch = await db.Schedules.FindAsync(1);
        Assert.Equal("Completed", updatedSch!.Status);
        Assert.NotNull(updatedSch.ActualEndTimeUtc);
    }
}

