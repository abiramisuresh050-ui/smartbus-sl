using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Routes.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class RouteManagementTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed sample routes
        var route1 = new Route
        {
            RouteId = "ROUTE-100",
            RouteNumber = "100",
            Origin = "Panadura",
            Destination = "Colombo Fort",
            TotalDistanceKm = 28.5m,
            EstimatedDurationMin = 75,
            CreatedAtUtc = DateTime.UtcNow
        };

        var route2 = new Route
        {
            RouteId = "ROUTE-138",
            RouteNumber = "138",
            Origin = "Homagama",
            Destination = "Pettah",
            TotalDistanceKm = 24.0m,
            EstimatedDurationMin = 65,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Routes.AddRange(route1, route2);

        // Seed stops for ROUTE-100
        context.Stops.AddRange(
            new Stop
            {
                StopId = "STOP-100-01",
                RouteId = "ROUTE-100",
                Name = "Panadura Clock Tower",
                Latitude = 6.7132m,
                Longitude = 79.9074m,
                SequenceOrder = 1
            },
            new Stop
            {
                StopId = "STOP-100-02",
                RouteId = "ROUTE-100",
                Name = "Moratuwa Junction",
                Latitude = 6.7735m,
                Longitude = 79.8826m,
                SequenceOrder = 2
            },
            new Stop
            {
                StopId = "STOP-100-03",
                RouteId = "ROUTE-100",
                Name = "Ratmalana Airport",
                Latitude = 6.8222m,
                Longitude = 79.8861m,
                SequenceOrder = 3
            }
        );

        // Seed stops for ROUTE-138
        context.Stops.Add(new Stop
        {
            StopId = "STOP-138-01",
            RouteId = "ROUTE-138",
            Name = "Homagama Hospital",
            Latitude = 6.8431m,
            Longitude = 80.0031m,
            SequenceOrder = 1
        });

        // Seed buses
        context.Buses.AddRange(
            new Bus
            {
                BusId = "BUS-100-01",
                RegistrationNumber = "ND-1001",
                Capacity = 54,
                Model = "Ashok Leyland",
                IsActive = true,
                CurrentRouteId = "ROUTE-100",
                CreatedAtUtc = DateTime.UtcNow
            },
            new Bus
            {
                BusId = "BUS-100-02",
                RegistrationNumber = "ND-1002",
                Capacity = 45,
                Model = "Isuzu Journey",
                IsActive = false,
                CurrentRouteId = "ROUTE-100",
                CreatedAtUtc = DateTime.UtcNow
            }
        );

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task GetAllRoutes_ReturnsAllRoutesWithCorrectMetrics()
    {
        using var db = CreateDbContext();

        var result = await AdminRouteEndpoints.GetAllRoutes(db);

        var okResult = Assert.IsType<Ok<List<RouteDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Count);

        var route100 = okResult.Value.First(r => r.RouteId == "ROUTE-100");
        Assert.Equal("100", route100.RouteNumber);
        Assert.Equal(3, route100.StopsCount);
        Assert.Equal(1, route100.ActiveBusesCount); // 1 active out of 2 assigned
        Assert.Equal(3, route100.Stops.Count);
        Assert.Equal(2, route100.AssignedBuses.Count);
    }

    [Fact]
    public async Task GetAllRoutes_WithSearchFilter_FiltersCorrectly()
    {
        using var db = CreateDbContext();

        var result = await AdminRouteEndpoints.GetAllRoutes(db, search: "Homagama");

        var okResult = Assert.IsType<Ok<List<RouteDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("ROUTE-138", okResult.Value[0].RouteId);
    }

    [Fact]
    public async Task GetAllRoutes_WithSortByDistance_SortsAscending()
    {
        using var db = CreateDbContext();

        var result = await AdminRouteEndpoints.GetAllRoutes(db, sortBy: "distance");

        var okResult = Assert.IsType<Ok<List<RouteDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Count);
        Assert.Equal(24.0m, okResult.Value[0].TotalDistanceKm); // Route 138 is 24.0km
        Assert.Equal(28.5m, okResult.Value[1].TotalDistanceKm); // Route 100 is 28.5km
    }

    [Fact]
    public async Task GetRouteById_ExistingRoute_ReturnsOrderedStops()
    {
        using var db = CreateDbContext();

        var result = await AdminRouteEndpoints.GetRouteById("ROUTE-100", db);

        var okResult = Assert.IsType<Ok<RouteDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("ROUTE-100", okResult.Value.RouteId);
        Assert.Equal(3, okResult.Value.Stops.Count);

        // Verify stops are ordered by SequenceOrder ascending
        Assert.Equal(1, okResult.Value.Stops[0].SequenceOrder);
        Assert.Equal("Panadura Clock Tower", okResult.Value.Stops[0].Name);
        Assert.Equal(2, okResult.Value.Stops[1].SequenceOrder);
        Assert.Equal(3, okResult.Value.Stops[2].SequenceOrder);
    }

    [Fact]
    public async Task GetRouteById_NonExistent_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await AdminRouteEndpoints.GetRouteById("ROUTE-999", db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task GetRouteById_EmptyId_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var result = await AdminRouteEndpoints.GetRouteById("", db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task CreateRoute_ValidData_CreatesRouteWithInitialStops()
    {
        using var db = CreateDbContext();

        var request = new CreateRouteRequest
        {
            RouteId = "ROUTE-177",
            RouteNumber = "177",
            Origin = "Kaduwela",
            Destination = "Kollupitiya",
            TotalDistanceKm = 18.2m,
            EstimatedDurationMin = 50,
            InitialStops = new List<CreateStopRequest>
            {
                new() { Name = "Kaduwela Bus Stand", Latitude = 6.9333m, Longitude = 79.9833m, SequenceOrder = 1 },
                new() { Name = "Malabe Junction", Latitude = 6.9038m, Longitude = 79.9549m, SequenceOrder = 2 }
            }
        };

        var result = await AdminRouteEndpoints.CreateRoute(request, db);

        var createdResult = Assert.IsType<Created<RouteDto>>(result);
        Assert.NotNull(createdResult.Value);
        Assert.Equal("ROUTE-177", createdResult.Value.RouteId);
        Assert.Equal("177", createdResult.Value.RouteNumber);
        Assert.Equal(2, createdResult.Value.StopsCount);
        Assert.Equal(2, createdResult.Value.Stops.Count);

        var dbRoute = await db.Routes.Include(r => r.Stops).FirstOrDefaultAsync(r => r.RouteId == "ROUTE-177");
        Assert.NotNull(dbRoute);
        Assert.Equal(2, dbRoute.Stops.Count);
    }

    [Fact]
    public async Task CreateRoute_AutoGeneratesRouteId_WhenEmpty()
    {
        using var db = CreateDbContext();

        var request = new CreateRouteRequest
        {
            RouteNumber = "255",
            Origin = "Mount Lavinia",
            Destination = "Kottawa",
            TotalDistanceKm = 17.5m,
            EstimatedDurationMin = 45
        };

        var result = await AdminRouteEndpoints.CreateRoute(request, db);

        var createdResult = Assert.IsType<Created<RouteDto>>(result);
        Assert.NotNull(createdResult.Value);
        Assert.Equal("ROUTE-255", createdResult.Value.RouteId);
    }

    [Fact]
    public async Task CreateRoute_DuplicateRouteNumber_ReturnsConflict()
    {
        using var db = CreateDbContext();

        var request = new CreateRouteRequest
        {
            RouteNumber = "100", // Already exists
            Origin = "Test Origin",
            Destination = "Test Dest",
            TotalDistanceKm = 10,
            EstimatedDurationMin = 30
        };

        var result = await AdminRouteEndpoints.CreateRoute(request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, statusResult.StatusCode);
    }

    [Fact]
    public async Task CreateRoute_InvalidDistanceOrDuration_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var request = new CreateRouteRequest
        {
            RouteNumber = "999",
            Origin = "A",
            Destination = "B",
            TotalDistanceKm = -5, // Invalid
            EstimatedDurationMin = 0 // Invalid
        };

        var result = await AdminRouteEndpoints.CreateRoute(request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task UpdateRoute_ValidData_UpdatesSuccessfully()
    {
        using var db = CreateDbContext();

        var request = new UpdateRouteRequest
        {
            RouteNumber = "100",
            Origin = "Panadura Central",
            Destination = "Fort Station",
            TotalDistanceKm = 29.0m,
            EstimatedDurationMin = 80
        };

        var result = await AdminRouteEndpoints.UpdateRoute("ROUTE-100", request, db);

        var okResult = Assert.IsType<Ok<RouteDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("Panadura Central", okResult.Value.Origin);
        Assert.Equal("Fort Station", okResult.Value.Destination);
        Assert.Equal(29.0m, okResult.Value.TotalDistanceKm);
        Assert.Equal(80, okResult.Value.EstimatedDurationMin);
    }

    [Fact]
    public async Task UpdateRoute_DuplicateRouteNumber_ReturnsConflict()
    {
        using var db = CreateDbContext();

        var request = new UpdateRouteRequest
        {
            RouteNumber = "138", // Already used by ROUTE-138
            Origin = "Panadura",
            Destination = "Colombo Fort",
            TotalDistanceKm = 28.5m,
            EstimatedDurationMin = 75
        };

        var result = await AdminRouteEndpoints.UpdateRoute("ROUTE-100", request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, statusResult.StatusCode);
    }

    [Fact]
    public async Task UpdateRoute_NonExistent_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new UpdateRouteRequest
        {
            RouteNumber = "999",
            Origin = "Origin",
            Destination = "Dest",
            TotalDistanceKm = 10,
            EstimatedDurationMin = 20
        };

        var result = await AdminRouteEndpoints.UpdateRoute("NON-EXISTENT", request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task DeleteRoute_CascadesStopsAndUnassignsBuses()
    {
        using var db = CreateDbContext();

        // ROUTE-100 has 3 stops and 2 buses assigned
        var result = await AdminRouteEndpoints.DeleteRoute("ROUTE-100", db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        // Verify route is deleted
        var route = await db.Routes.FirstOrDefaultAsync(r => r.RouteId == "ROUTE-100");
        Assert.Null(route);

        // Verify stops were cascade removed
        var remainingStops = await db.Stops.Where(s => s.RouteId == "ROUTE-100").ToListAsync();
        Assert.Empty(remainingStops);

        // Verify buses were safely unassigned
        var buses = await db.Buses.Where(b => b.BusId.StartsWith("BUS-100")).ToListAsync();
        Assert.All(buses, b => Assert.Null(b.CurrentRouteId));
    }

    [Fact]
    public async Task DeleteRoute_NonExistent_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await AdminRouteEndpoints.DeleteRoute("NON-EXISTENT", db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task AddStopToRoute_ValidStop_AddsSuccessfully()
    {
        using var db = CreateDbContext();

        var request = new CreateStopRequest
        {
            Name = "Moratuwa Town Hall",
            Latitude = 6.7745m,
            Longitude = 79.8830m,
            SequenceOrder = 4
        };

        var result = await AdminRouteEndpoints.AddStopToRoute("ROUTE-100", request, db);

        var createdResult = Assert.IsType<Created<StopDto>>(result);
        Assert.NotNull(createdResult.Value);
        Assert.Equal("Moratuwa Town Hall", createdResult.Value.Name);
        Assert.Equal(4, createdResult.Value.SequenceOrder);
        Assert.Equal("ROUTE-100", createdResult.Value.RouteId);

        var stopInDb = await db.Stops.FirstOrDefaultAsync(s => s.StopId == createdResult.Value.StopId);
        Assert.NotNull(stopInDb);
    }

    [Fact]
    public async Task AddStopToRoute_NonExistentRoute_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new CreateStopRequest
        {
            Name = "Somewhere",
            Latitude = 6.9m,
            Longitude = 79.9m
        };

        var result = await AdminRouteEndpoints.AddStopToRoute("ROUTE-999", request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task AddStopToRoute_InvalidCoordinates_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var request = new CreateStopRequest
        {
            Name = "Somewhere",
            Latitude = 95.0m, // Invalid (> 90)
            Longitude = 79.9m
        };

        var result = await AdminRouteEndpoints.AddStopToRoute("ROUTE-100", request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task UpdateStop_ValidData_UpdatesSuccessfully()
    {
        using var db = CreateDbContext();

        var request = new UpdateStopRequest
        {
            Name = "Panadura Main Clock Tower",
            Latitude = 6.7135m,
            Longitude = 79.9076m,
            SequenceOrder = 1
        };

        var result = await AdminRouteEndpoints.UpdateStop("ROUTE-100", "STOP-100-01", request, db);

        var okResult = Assert.IsType<Ok<StopDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("Panadura Main Clock Tower", okResult.Value.Name);
        Assert.Equal(6.7135m, okResult.Value.Latitude);

        var stopInDb = await db.Stops.FirstOrDefaultAsync(s => s.StopId == "STOP-100-01");
        Assert.NotNull(stopInDb);
        Assert.Equal("Panadura Main Clock Tower", stopInDb.Name);
    }

    [Fact]
    public async Task UpdateStop_NonExistentStop_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var request = new UpdateStopRequest
        {
            Name = "Non Existent",
            Latitude = 6.7m,
            Longitude = 79.9m
        };

        var result = await AdminRouteEndpoints.UpdateStop("ROUTE-100", "STOP-NONEXISTENT", request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task DeleteStop_RemovesStopSuccessfully()
    {
        using var db = CreateDbContext();

        var result = await AdminRouteEndpoints.DeleteStop("ROUTE-100", "STOP-100-02", db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var deletedStop = await db.Stops.FirstOrDefaultAsync(s => s.StopId == "STOP-100-02");
        Assert.Null(deletedStop);
    }

    [Fact]
    public async Task ReorderStops_UpdatesSequenceOrderCorrectly()
    {
        using var db = CreateDbContext();

        // Invert order: STOP-100-03, STOP-100-02, STOP-100-01
        var request = new ReorderStopsRequest
        {
            StopIds = new List<string> { "STOP-100-03", "STOP-100-02", "STOP-100-01" }
        };

        var result = await AdminRouteEndpoints.ReorderStops("ROUTE-100", request, db);

        var okResult = Assert.IsType<Ok<List<StopDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(3, okResult.Value.Count);

        Assert.Equal("STOP-100-03", okResult.Value[0].StopId);
        Assert.Equal(1, okResult.Value[0].SequenceOrder);

        Assert.Equal("STOP-100-02", okResult.Value[1].StopId);
        Assert.Equal(2, okResult.Value[1].SequenceOrder);

        Assert.Equal("STOP-100-01", okResult.Value[2].StopId);
        Assert.Equal(3, okResult.Value[2].SequenceOrder);
    }
}
