using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.PassengerTransit;
using SmartBus.Application.Features.PassengerTransit.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class PassengerTransitTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // 1. Seed Passenger
        var passenger = new Passenger
        {
            Id = 1,
            FullName = "Amara Wickramasinghe",
            Email = "amara@commuter.lk",
            PhoneNumber = "0712345678",
            PasswordHash = "dummyhash",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Passengers.Add(passenger);

        // 2. Seed Route 100 (Panadura to Colombo Fort)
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
            Longitude = 79.8512m,
            SequenceOrder = 3
        });

        // 3. Seed Route 138 (Homagama to Pettah)
        var route138 = new Route
        {
            RouteId = "ROUTE-138",
            RouteNumber = "138",
            Origin = "Homagama",
            Destination = "Pettah",
            TotalDistanceKm = 24.0m,
            EstimatedDurationMin = 60,
            CreatedAtUtc = DateTime.UtcNow
        };

        route138.Stops.Add(new Stop
        {
            StopId = "STOP-138-01",
            RouteId = "ROUTE-138",
            Name = "Homagama Station",
            Latitude = 6.8415m,
            Longitude = 80.0032m,
            SequenceOrder = 1
        });

        route138.Stops.Add(new Stop
        {
            StopId = "STOP-138-02",
            RouteId = "ROUTE-138",
            Name = "Nugegoda Supermarket",
            Latitude = 6.8722m,
            Longitude = 79.8988m,
            SequenceOrder = 2
        });

        route138.Stops.Add(new Stop
        {
            StopId = "STOP-138-03",
            RouteId = "ROUTE-138",
            Name = "Colombo Fort Terminal",
            Latitude = 6.9344m,
            Longitude = 79.8512m,
            SequenceOrder = 3
        });

        context.Routes.AddRange(route100, route138);

        // 4. Seed Buses
        var bus1 = new Bus
        {
            BusId = "BUS-100-01",
            RegistrationNumber = "WP-ND-4521",
            Model = "Ashok Leyland Viking",
            Capacity = 54,
            IsActive = true,
            CurrentRouteId = "ROUTE-100",
            CreatedAtUtc = DateTime.UtcNow
        };

        var bus2 = new Bus
        {
            BusId = "BUS-138-01",
            RegistrationNumber = "WP-NB-8899",
            Model = "Yutong AC Luxury",
            Capacity = 45,
            IsActive = true,
            CurrentRouteId = "ROUTE-138",
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Buses.AddRange(bus1, bus2);

        // 5. Seed Driver
        var driver = new Driver
        {
            Id = 1,
            DriverNumber = "DRV-100-01",
            FullName = "Kasun Bandara",
            NicNumber = "199012345678",
            LicenseNumber = "B-9988776",
            ContactNumber = "0771122334",
            IsActive = true,
            AssignedBusId = "BUS-100-01",
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Drivers.Add(driver);

        // 6. Seed Active Schedule for BUS-100-01
        var activeSchedule = new Schedule
        {
            Id = 10,
            RouteId = "ROUTE-100",
            BusId = "BUS-100-01",
            DriverId = 1,
            DepartureTime = new TimeSpan(7, 0, 0),
            ArrivalTime = new TimeSpan(8, 15, 0),
            Direction = "Outbound",
            TripType = "Morning Peak",
            Status = "Active",
            CurrentStopSequence = 1, // At Panadura Stand
            ActualStartTimeUtc = DateTime.UtcNow.AddMinutes(-5),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        // Scheduled future trip
        var futureSchedule = new Schedule
        {
            Id = 11,
            RouteId = "ROUTE-100",
            BusId = "BUS-100-01",
            DriverId = 1,
            DepartureTime = new TimeSpan(9, 30, 0),
            ArrivalTime = new TimeSpan(10, 45, 0),
            Direction = "Outbound",
            TripType = "Regular",
            Status = "Scheduled",
            CurrentStopSequence = 1,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Schedules.AddRange(activeSchedule, futureSchedule);

        // 7. Seed GPS & Occupancy for BUS-100-01
        context.GpsLocations.Add(new GpsLocation
        {
            LocationId = 1,
            BusId = "BUS-100-01",
            Latitude = 6.7135m,
            Longitude = 79.9076m,
            SpeedKmh = 25.5m,
            RecordedAtUtc = DateTime.UtcNow
        });

        context.OccupancyLogs.Add(new OccupancyLog
        {
            LogId = 1,
            BusId = "BUS-100-01",
            InCount = 18,
            OutCount = 0,
            CurrentOccupancy = 18,
            OccupancyRate = 33.3m,
            CrowdLevel = "Low",
            RecordedAtUtc = DateTime.UtcNow
        });

        context.SaveChanges();
        return context;
    }

    private ClaimsPrincipal CreatePassengerClaims(int passengerId = 1)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, passengerId.ToString()),
            new Claim(ClaimTypes.Role, "Passenger")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    [Fact]
    public async Task SearchStops_ByKeyword_ReturnsMatchingStops()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.SearchStops(db, search: "Panadura");

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<List<PassengerStopSearchDto>>>(result);
        Assert.NotEmpty(typed.Value!);
        Assert.Contains(typed.Value!, s => s.Name == "Panadura Stand");
        Assert.All(typed.Value!, s => Assert.Equal("ROUTE-100", s.RouteId));
    }

    [Fact]
    public async Task SearchStops_WithCoordinates_SortsByDistance()
    {
        using var db = CreateDbContext();

        // Location close to Panadura (6.7130, 79.9070)
        var result = await PassengerTransitEndpoints.SearchStops(db, lat: 6.7130m, lng: 79.9070m, limit: 10);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<List<PassengerStopSearchDto>>>(result);
        Assert.NotEmpty(typed.Value!);
        Assert.Equal("Panadura Stand", typed.Value![0].Name);
        Assert.NotNull(typed.Value![0].DistanceMeters);
        Assert.True(typed.Value![0].DistanceMeters < 500); // within 500 meters
    }

    [Fact]
    public async Task FindRoutes_MissingInputs_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.FindRoutes(db, originQuery: null, destinationQuery: null);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task FindRoutes_NoMatchingRoutes_ReturnsZeroFoundRoutes()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.FindRoutes(db, originQuery: "Panadura", destinationQuery: "Kandy");

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<JourneyPlanResponseDto>>(result);
        Assert.Equal(0, typed.Value!.FoundRoutesCount);
        Assert.Empty(typed.Value.Options);
    }

    [Fact]
    public async Task FindRoutes_ValidOriginAndDestination_ReturnsMatchingCorridorWithDynamicEtaAndFare()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.FindRoutes(db, originQuery: "Panadura Stand", destinationQuery: "Colombo Fort Terminal");

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<JourneyPlanResponseDto>>(result);
        Assert.Equal(1, typed.Value!.FoundRoutesCount);

        var option = typed.Value.Options[0];
        Assert.Equal("ROUTE-100", option.RouteId);
        Assert.Equal("100", option.RouteNumber);
        Assert.Equal(3, option.StopsCount);
        Assert.True(option.EstimatedFareLkr > 30m);
        Assert.NotEmpty(option.ActiveBuses);
        Assert.NotEmpty(option.NextScheduledRuns);

        // Active bus check
        var activeBus = option.ActiveBuses[0];
        Assert.Equal("BUS-100-01", activeBus.BusId);
        Assert.Equal(18, activeBus.CurrentOccupancy);
        Assert.Equal("Low", activeBus.CrowdLevel);
        Assert.Equal("AtStation", activeBus.EtaStatus);
        Assert.Equal(0, activeBus.EtaToOriginMin);
    }

    [Fact]
    public async Task FindRoutes_BusApproachingDownstream_ComputesEtaMinutes()
    {
        using var db = CreateDbContext();

        // Search from Moratuwa (Stop #2) to Fort (Stop #3) while Bus is at Panadura (Stop #1)
        var result = await PassengerTransitEndpoints.FindRoutes(db, originQuery: "Moratuwa Junction", destinationQuery: "Colombo Fort Terminal");

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<JourneyPlanResponseDto>>(result);
        var activeBus = typed.Value!.Options[0].ActiveBuses[0];

        Assert.Equal(1, activeBus.RemainingStopsToOrigin);
        Assert.True(activeBus.EtaToOriginMin > 0);
    }

    [Fact]
    public async Task GetBusLiveTracking_ValidBusId_ReturnsTelemetryAndStopProgression()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.GetBusLiveTracking("BUS-100-01", db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<PassengerBusLiveDetailDto>>(result);
        Assert.Equal("BUS-100-01", typed.Value!.BusId);
        Assert.Equal("WP-ND-4521", typed.Value.RegistrationNumber);
        Assert.Equal("Panadura Stand", typed.Value.CurrentStopName);
        Assert.Equal("Moratuwa Junction", typed.Value.NextStopName);
        Assert.Equal(3, typed.Value.StopProgression.Count);
        Assert.Equal("Current", typed.Value.StopProgression[0].Status);
        Assert.Equal("Upcoming", typed.Value.StopProgression[1].Status);
    }

    [Fact]
    public async Task GetBusLiveTracking_NonExistentBus_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.GetBusLiveTracking("NON-EXISTENT", db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task GetRouteLiveMap_ValidRouteId_ReturnsCorridorOverlaysAndActiveBuses()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.GetRouteLiveMap("ROUTE-100", db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<PassengerCorridorMapDto>>(result);
        Assert.Equal("ROUTE-100", typed.Value!.RouteId);
        Assert.Equal("100", typed.Value.RouteNumber);
        Assert.Equal(3, typed.Value.Stops.Count);
        Assert.Single(typed.Value.ActiveBuses);
        Assert.Equal("BUS-100-01", typed.Value.ActiveBuses[0].BusId);
    }

    [Fact]
    public async Task GetRouteLiveMap_NonExistentRoute_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.GetRouteLiveMap("ROUTE-INVALID", db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task GetStationArrivals_ValidStation_ReturnsUpcomingBusesAndEtaCountdown()
    {
        using var db = CreateDbContext();

        // Check arrivals for Colombo Fort Terminal (served by both Route 100 & 138)
        var result = await PassengerTransitEndpoints.GetStationArrivals("STOP-100-03", db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<PassengerStationArrivalBoardDto>>(result);
        Assert.Equal("Colombo Fort Terminal", typed.Value!.StationName);
        Assert.NotEmpty(typed.Value.Arrivals);

        var liveBus = typed.Value.Arrivals.FirstOrDefault(a => a.IsLiveTracked);
        Assert.NotNull(liveBus);
        Assert.Equal("BUS-100-01", liveBus.BusId);
        Assert.NotNull(liveBus.EstimatedEtaMinutes);
    }

    [Fact]
    public async Task GetStationArrivals_NonExistentStation_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.GetStationArrivals("STOP-GHOST", db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task AddPassengerFavorite_ValidRoute_CreatesFavorite()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var request = new CreatePassengerFavoriteRequest
        {
            Type = "Route",
            RouteId = "ROUTE-100",
            CustomLabel = "Daily Office Route"
        };

        var result = await PassengerTransitEndpoints.AddPassengerFavorite(principal, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        var typed = Assert.IsType<Created<PassengerFavoriteDto>>(result);
        Assert.Equal("ROUTE-100", typed.Value!.RouteId);
        Assert.Equal("Daily Office Route", typed.Value.CustomLabel);
        Assert.Equal(1, typed.Value.PassengerId);
    }

    [Fact]
    public async Task AddPassengerFavorite_DuplicateRoute_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var request = new CreatePassengerFavoriteRequest
        {
            Type = "Route",
            RouteId = "ROUTE-100",
            CustomLabel = "Daily Office Route"
        };

        await PassengerTransitEndpoints.AddPassengerFavorite(principal, request, db);
        var duplicateResult = await PassengerTransitEndpoints.AddPassengerFavorite(principal, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(duplicateResult);
        Assert.Equal(StatusCodes.Status409Conflict, statusResult.StatusCode);
    }

    [Fact]
    public async Task AddPassengerFavorite_ValidStop_CreatesFavorite()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var request = new CreatePassengerFavoriteRequest
        {
            Type = "Stop",
            StopId = "STOP-100-01",
            CustomLabel = "Home Stand"
        };

        var result = await PassengerTransitEndpoints.AddPassengerFavorite(principal, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        var typed = Assert.IsType<Created<PassengerFavoriteDto>>(result);
        Assert.Equal("STOP-100-01", typed.Value!.StopId);
        Assert.Equal("Home Stand", typed.Value.CustomLabel);
    }

    [Fact]
    public async Task GetPassengerFavorites_ReturnsCommuterFavorites()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        await PassengerTransitEndpoints.AddPassengerFavorite(principal, new CreatePassengerFavoriteRequest
        {
            Type = "Route",
            RouteId = "ROUTE-100",
            CustomLabel = "Office"
        }, db);

        var result = await PassengerTransitEndpoints.GetPassengerFavorites(principal, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<List<PassengerFavoriteDto>>>(result);
        Assert.Single(typed.Value!);
        Assert.Equal("ROUTE-100", typed.Value![0].RouteId);
        Assert.Equal("Office", typed.Value![0].CustomLabel);
    }

    [Fact]
    public async Task DeletePassengerFavorite_ExistingFavorite_RemovesSuccessfully()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var created = await PassengerTransitEndpoints.AddPassengerFavorite(principal, new CreatePassengerFavoriteRequest
        {
            Type = "Route",
            RouteId = "ROUTE-100"
        }, db);

        var typedCreated = Assert.IsType<Created<PassengerFavoriteDto>>(created);
        var favId = typedCreated.Value!.Id;

        var deleteResult = await PassengerTransitEndpoints.DeletePassengerFavorite(favId, principal, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(deleteResult);
        Assert.Equal(StatusCodes.Status204NoContent, statusResult.StatusCode);

        var remaining = await db.PassengerFavorites.CountAsync();
        Assert.Equal(0, remaining);
    }

    [Fact]
    public void PassengerTransitHelpers_CalculateDistanceKm_CalculatesAccurateHaversine()
    {
        // Colombo (6.9271, 79.8612) to Galle (6.0535, 80.2210) ~ 104 km
        var dist = PassengerTransitHelpers.CalculateDistanceKm(6.9271m, 79.8612m, 6.0535m, 80.2210m);

        Assert.True(dist > 100 && dist < 120, $"Expected ~104 km, got {dist}");
    }

    [Fact]
    public void PassengerTransitHelpers_CalculateEstimatedFareLkr_ComputesDistanceAndModelFare()
    {
        // Short ride <= 2.5 km -> 30 LKR
        var shortFare = PassengerTransitHelpers.CalculateEstimatedFareLkr(2.0m);
        Assert.Equal(30.00m, shortFare);

        // 10 km ride -> 30 + (7.5 * 12) = 30 + 90 = 120 LKR
        var regularFare = PassengerTransitHelpers.CalculateEstimatedFareLkr(10.0m);
        Assert.Equal(120.00m, regularFare);

        // 10 km luxury AC ride -> 120 * 1.35 = 162 LKR
        var luxuryFare = PassengerTransitHelpers.CalculateEstimatedFareLkr(10.0m, "Yutong AC Luxury");
        Assert.Equal(162.00m, luxuryFare);
    }

    [Fact]
    public void PassengerTransitHelpers_CalculateDynamicEta_ComputesAtStationAndEnRoute()
    {
        // Bus at same station as passenger
        var (atStationEta, atStationStatus) = PassengerTransitHelpers.CalculateDynamicEta(
            busStopSequence: 2,
            targetStopSequence: 2,
            totalStops: 5,
            routeDurationMin: 45);

        Assert.Equal(0, atStationEta);
        Assert.Equal("AtStation", atStationStatus);

        // Bus already passed passenger's station
        var (departedEta, departedStatus) = PassengerTransitHelpers.CalculateDynamicEta(
            busStopSequence: 4,
            targetStopSequence: 2,
            totalStops: 5,
            routeDurationMin: 45);

        Assert.Null(departedEta);
        Assert.Equal("Departed", departedStatus);

        // Bus 1 stop away approaching passenger's station
        var (approachingEta, approachingStatus) = PassengerTransitHelpers.CalculateDynamicEta(
            busStopSequence: 1,
            targetStopSequence: 2,
            totalStops: 5,
            routeDurationMin: 20);

        Assert.NotNull(approachingEta);
        Assert.True(approachingEta > 0);
    }
}
