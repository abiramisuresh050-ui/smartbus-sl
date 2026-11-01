using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Buses.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;

namespace SmartBus.Tests;

public class BusManagementTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed a sample transit route
        var route = new Route
        {
            RouteId = "ROUTE-750",
            RouteNumber = "750",
            Origin = "Colombo Fort",
            Destination = "Athurugiriya",
            TotalDistanceKm = 21.5m,
            EstimatedDurationMin = 55
        };
        context.Routes.Add(route);

        // Seed sample buses
        context.Buses.AddRange(
            new Bus
            {
                BusId = "BUS-750-01",
                RegistrationNumber = "ND-4521",
                Capacity = 54,
                Model = "Ashok Leyland Viking",
                IsActive = true,
                CurrentRouteId = "ROUTE-750",
                CreatedAtUtc = DateTime.UtcNow
            },
            new Bus
            {
                BusId = "BUS-750-02",
                RegistrationNumber = "WP-8932",
                Capacity = 50,
                Model = "Tata Marcopolo",
                IsActive = false,
                CurrentRouteId = null,
                CreatedAtUtc = DateTime.UtcNow
            }
        );

        // Seed driver assigned to BUS-750-01
        context.Drivers.Add(new Driver
        {
            Id = 1,
            DriverNumber = "DRV-750-01",
            FullName = "Kamal Silva",
            NicNumber = "198212345678",
            LicenseNumber = "B-8923412",
            ContactNumber = "0771234567",
            IsActive = true,
            AssignedBusId = "BUS-750-01",
            CreatedAtUtc = DateTime.UtcNow
        });

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task GetAllBuses_NoFilter_ReturnsAllBusesWithAssignedDriverNames()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.GetAllBuses(db);

        var okResult = Assert.IsType<Ok<List<BusDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Count);

        var bus1 = okResult.Value.First(b => b.BusId == "BUS-750-01");
        Assert.Equal("ND-4521", bus1.RegistrationNumber);
        Assert.Equal("750", bus1.CurrentRouteNumber);
        Assert.Equal(1, bus1.AssignedDriversCount);
        Assert.Contains("Kamal Silva", bus1.AssignedDriverNames);
    }

    [Fact]
    public async Task GetAllBuses_FilterBySearch_ReturnsMatchingBuses()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.GetAllBuses(db, search: "Marcopolo");

        var okResult = Assert.IsType<Ok<List<BusDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("BUS-750-02", okResult.Value[0].BusId);
    }

    [Fact]
    public async Task GetAllBuses_FilterByActive_ReturnsActiveBusesOnly()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.GetAllBuses(db, isActive: true);

        var okResult = Assert.IsType<Ok<List<BusDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("BUS-750-01", okResult.Value[0].BusId);
    }

    [Fact]
    public async Task GetAllBuses_FilterByRouteId_ReturnsCorridorBuses()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.GetAllBuses(db, routeId: "ROUTE-750");

        var okResult = Assert.IsType<Ok<List<BusDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("BUS-750-01", okResult.Value[0].BusId);
    }

    [Fact]
    public async Task GetAvailableRoutes_ReturnsSeededRoutes()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.GetAvailableRoutes(db);

        var okResult = Assert.IsType<Ok<List<RouteOptionDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("ROUTE-750", okResult.Value[0].RouteId);
        Assert.Equal("750", okResult.Value[0].RouteNumber);
    }

    [Fact]
    public async Task GetBusById_ExistingId_ReturnsBusDto()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.GetBusById("BUS-750-01", db);

        var okResult = Assert.IsType<Ok<BusDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("BUS-750-01", okResult.Value.BusId);
        Assert.Equal("ND-4521", okResult.Value.RegistrationNumber);
        Assert.Equal(54, okResult.Value.Capacity);
    }

    [Fact]
    public async Task GetBusById_NonExistentId_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.GetBusById("BUS-UNKNOWN", db);

        var notFoundResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, notFoundResult.StatusCode);
    }

    [Fact]
    public async Task CreateBus_ValidPayload_ReturnsCreatedBus()
    {
        using var db = CreateDbContext();

        var request = new CreateBusRequest
        {
            BusId = "BUS-750-03",
            RegistrationNumber = "NC-1928",
            Capacity = 54,
            Model = "Yutong ZK6118",
            CurrentRouteId = "ROUTE-750",
            IsActive = true
        };

        var result = await AdminBusEndpoints.CreateBus(request, db);

        var createdResult = Assert.IsType<Created<BusDto>>(result);
        Assert.NotNull(createdResult.Value);
        Assert.Equal("BUS-750-03", createdResult.Value.BusId);
        Assert.Equal("NC-1928", createdResult.Value.RegistrationNumber);
        Assert.Equal("ROUTE-750", createdResult.Value.CurrentRouteId);

        // Verify in database
        var inDb = await db.Buses.FindAsync("BUS-750-03");
        Assert.NotNull(inDb);
        Assert.Equal("NC-1928", inDb.RegistrationNumber);
    }

    [Fact]
    public async Task CreateBus_DuplicateBusId_ReturnsConflict()
    {
        using var db = CreateDbContext();

        var request = new CreateBusRequest
        {
            BusId = "BUS-750-01", // already exists
            RegistrationNumber = "NA-9999",
            Capacity = 50
        };

        var result = await AdminBusEndpoints.CreateBus(request, db);

        var conflictResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflictResult.StatusCode);
    }

    [Fact]
    public async Task CreateBus_DuplicateRegistrationNumber_ReturnsConflict()
    {
        using var db = CreateDbContext();

        var request = new CreateBusRequest
        {
            BusId = "BUS-750-99",
            RegistrationNumber = "ND-4521", // already exists on BUS-750-01
            Capacity = 50
        };

        var result = await AdminBusEndpoints.CreateBus(request, db);

        var conflictResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflictResult.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(150)]
    public async Task CreateBus_InvalidCapacity_ReturnsBadRequest(int capacity)
    {
        using var db = CreateDbContext();

        var request = new CreateBusRequest
        {
            BusId = "BUS-750-10",
            RegistrationNumber = "NB-1122",
            Capacity = capacity
        };

        var result = await AdminBusEndpoints.CreateBus(request, db);

        var badRequestResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task CreateBus_NonExistentRoute_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var request = new CreateBusRequest
        {
            BusId = "BUS-750-10",
            RegistrationNumber = "NB-1122",
            Capacity = 54,
            CurrentRouteId = "ROUTE-NON-EXISTENT"
        };

        var result = await AdminBusEndpoints.CreateBus(request, db);

        var badRequestResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task UpdateBus_ValidPayload_UpdatesBus()
    {
        using var db = CreateDbContext();

        var request = new UpdateBusRequest
        {
            RegistrationNumber = "ND-4521-UPDATED",
            Model = "Ashok Leyland Viking Pro",
            Capacity = 58,
            CurrentRouteId = "ROUTE-750",
            IsActive = false
        };

        var result = await AdminBusEndpoints.UpdateBus("BUS-750-01", request, db);

        var okResult = Assert.IsType<Ok<BusDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("ND-4521-UPDATED", okResult.Value.RegistrationNumber);
        Assert.Equal(58, okResult.Value.Capacity);
        Assert.False(okResult.Value.IsActive);

        var inDb = await db.Buses.FindAsync("BUS-750-01");
        Assert.Equal(58, inDb!.Capacity);
        Assert.False(inDb.IsActive);
    }

    [Fact]
    public async Task UpdateBus_DuplicateRegistrationNumberOnOtherBus_ReturnsConflict()
    {
        using var db = CreateDbContext();

        var request = new UpdateBusRequest
        {
            RegistrationNumber = "WP-8932", // already on BUS-750-02
            Capacity = 54
        };

        var result = await AdminBusEndpoints.UpdateBus("BUS-750-01", request, db);

        var conflictResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflictResult.StatusCode);
    }

    [Fact]
    public async Task ToggleBusStatus_InvertsActiveStatus()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.ToggleBusStatus("BUS-750-01", db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var bus = await db.Buses.FindAsync("BUS-750-01");
        Assert.False(bus!.IsActive);

        // Toggle back
        await AdminBusEndpoints.ToggleBusStatus("BUS-750-01", db);
        Assert.True(bus.IsActive);
    }

    [Fact]
    public async Task DeleteBus_ExistingBus_DeletesAndUnassignsDriverSafely()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.DeleteBus("BUS-750-01", db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var bus = await db.Buses.FindAsync("BUS-750-01");
        Assert.Null(bus);

        // Check that driver assigned to this bus was safely unassigned
        var driver = await db.Drivers.FindAsync(1);
        Assert.Null(driver!.AssignedBusId);
    }

    [Fact]
    public async Task DeleteBus_NonExistentBus_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await AdminBusEndpoints.DeleteBus("BUS-GHOST", db);

        var notFoundResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, notFoundResult.StatusCode);
    }
}

