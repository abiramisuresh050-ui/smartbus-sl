using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Drivers.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;

namespace SmartBus.Tests;

public class DriverManagementTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed a sample bus
        var bus = new Bus
        {
            BusId = "BUS-750-01",
            RegistrationNumber = "ND-4521",
            Capacity = 54,
            Model = "Ashok Leyland Viking",
            IsActive = true
        };
        context.Buses.Add(bus);

        // Seed sample drivers
        context.Drivers.AddRange(
            new Driver
            {
                Id = 1,
                DriverNumber = "DRV-750-01",
                FullName = "Kamal Silva",
                NicNumber = "198212345678",
                LicenseNumber = "B-8923412",
                ContactNumber = "0771234567",
                Email = "kamal.silva@smartbus.lk",
                IsActive = true,
                AssignedBusId = "BUS-750-01",
                CreatedAtUtc = DateTime.UtcNow
            },
            new Driver
            {
                Id = 2,
                DriverNumber = "DRV-750-02",
                FullName = "Nimal Fernando",
                NicNumber = "197945678123",
                LicenseNumber = "B-4567812",
                ContactNumber = "0719876543",
                Email = "nimal.fernando@smartbus.lk",
                IsActive = false,
                AssignedBusId = null,
                CreatedAtUtc = DateTime.UtcNow
            }
        );

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task GetAllDrivers_ReturnsAllDriversWithBusRegistration()
    {
        using var db = CreateDbContext();

        var result = await AdminDriverEndpoints.GetAllDrivers(db);

        var okResult = Assert.IsType<Ok<List<DriverDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Count);

        var driver1 = okResult.Value.First(d => d.DriverNumber == "DRV-750-01");
        Assert.Equal("Kamal Silva", driver1.FullName);
        Assert.Equal("BUS-750-01", driver1.AssignedBusId);
        Assert.Equal("ND-4521", driver1.AssignedBusRegistration);
    }

    [Fact]
    public async Task GetAvailableBuses_ReturnsFleetBuses()
    {
        using var db = CreateDbContext();

        var result = await AdminDriverEndpoints.GetAvailableBuses(db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
    }

    [Fact]
    public async Task GetAllDrivers_WithSearchFilter_ReturnsFilteredResults()
    {
        using var db = CreateDbContext();

        var result = await AdminDriverEndpoints.GetAllDrivers(db, search: "kamal");

        var okResult = Assert.IsType<Ok<List<DriverDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("Kamal Silva", okResult.Value[0].FullName);
    }

    [Fact]
    public async Task GetAllDrivers_WithActiveFilter_ReturnsOnlyActiveDrivers()
    {
        using var db = CreateDbContext();

        var result = await AdminDriverEndpoints.GetAllDrivers(db, isActive: true);

        var okResult = Assert.IsType<Ok<List<DriverDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.True(okResult.Value[0].IsActive);
        Assert.Equal("DRV-750-01", okResult.Value[0].DriverNumber);
    }

    [Fact]
    public async Task GetDriverById_ExistingId_ReturnsDriverDto()
    {
        using var db = CreateDbContext();

        var result = await AdminDriverEndpoints.GetDriverById(1, db);

        var okResult = Assert.IsType<Ok<DriverDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("DRV-750-01", okResult.Value.DriverNumber);
        Assert.Equal("ND-4521", okResult.Value.AssignedBusRegistration);
    }

    [Fact]
    public async Task GetDriverById_NonExistingId_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await AdminDriverEndpoints.GetDriverById(999, db);

        var notFoundResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, notFoundResult.StatusCode);
    }

    [Fact]
    public async Task CreateDriver_ValidRequest_CreatesDriverAndReturnsCreated()
    {
        using var db = CreateDbContext();

        var request = new CreateDriverRequest
        {
            DriverNumber = "DRV-750-03",
            FullName = "Sunil Perera",
            NicNumber = "199012345678",
            LicenseNumber = "B-9988776",
            ContactNumber = "0723456789",
            Email = "sunil.perera@smartbus.lk",
            IsActive = true,
            AssignedBusId = "BUS-750-01"
        };

        var result = await AdminDriverEndpoints.CreateDriver(request, db);

        var createdResult = Assert.IsType<Created<DriverDto>>(result);
        Assert.NotNull(createdResult.Value);
        Assert.Equal("DRV-750-03", createdResult.Value.DriverNumber);
        Assert.Equal("ND-4521", createdResult.Value.AssignedBusRegistration);

        // Verify in DB
        var saved = await db.Drivers.FirstOrDefaultAsync(d => d.DriverNumber == "DRV-750-03");
        Assert.NotNull(saved);
        Assert.Equal("Sunil Perera", saved.FullName);
    }

    [Fact]
    public async Task CreateDriver_MissingFields_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var request = new CreateDriverRequest
        {
            DriverNumber = "",
            FullName = "",
            NicNumber = "",
            LicenseNumber = "",
            ContactNumber = ""
        };

        var result = await AdminDriverEndpoints.CreateDriver(request, db);

        var badRequestResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task CreateDriver_DuplicateDriverNumber_ReturnsConflict()
    {
        using var db = CreateDbContext();

        var request = new CreateDriverRequest
        {
            DriverNumber = "DRV-750-01", // already exists
            FullName = "New Driver",
            NicNumber = "200012345678",
            LicenseNumber = "B-0000000",
            ContactNumber = "0770000000"
        };

        var result = await AdminDriverEndpoints.CreateDriver(request, db);

        var conflictResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflictResult.StatusCode);
    }

    [Fact]
    public async Task CreateDriver_InvalidBusId_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var request = new CreateDriverRequest
        {
            DriverNumber = "DRV-999-99",
            FullName = "Unknown Bus Driver",
            NicNumber = "200099999999",
            LicenseNumber = "B-9999999",
            ContactNumber = "0779999999",
            AssignedBusId = "NON-EXISTENT-BUS"
        };

        var result = await AdminDriverEndpoints.CreateDriver(request, db);

        var badRequestResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task UpdateDriver_ValidData_UpdatesSuccessfully()
    {
        using var db = CreateDbContext();

        var request = new UpdateDriverRequest
        {
            FullName = "Kamal Silva Updated",
            NicNumber = "198212345678",
            LicenseNumber = "B-8923412",
            ContactNumber = "0779998877",
            Email = "kamal.updated@smartbus.lk",
            IsActive = false,
            AssignedBusId = null
        };

        var result = await AdminDriverEndpoints.UpdateDriver(1, request, db);

        var okResult = Assert.IsType<Ok<DriverDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("Kamal Silva Updated", okResult.Value.FullName);
        Assert.Equal("0779998877", okResult.Value.ContactNumber);
        Assert.False(okResult.Value.IsActive);
        Assert.Null(okResult.Value.AssignedBusId);
        Assert.NotNull(okResult.Value.UpdatedAtUtc);
    }

    [Fact]
    public async Task UpdateDriver_DuplicateNicFromOtherDriver_ReturnsConflict()
    {
        using var db = CreateDbContext();

        var request = new UpdateDriverRequest
        {
            FullName = "Kamal Silva",
            NicNumber = "197945678123", // Driver 2's NIC
            LicenseNumber = "B-8923412",
            ContactNumber = "0771234567"
        };

        var result = await AdminDriverEndpoints.UpdateDriver(1, request, db);

        var conflictResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflictResult.StatusCode);
    }

    [Fact]
    public async Task ToggleDriverStatus_TogglesActiveState()
    {
        using var db = CreateDbContext();

        // Initially Kamal is active (true)
        var result = await AdminDriverEndpoints.ToggleDriverStatus(1, db);
        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var driver = await db.Drivers.FindAsync(1);
        Assert.NotNull(driver);
        Assert.False(driver.IsActive);

        // Toggle again -> becomes active (true)
        await AdminDriverEndpoints.ToggleDriverStatus(1, db);
        Assert.True(driver.IsActive);
    }

    [Fact]
    public async Task DeleteDriver_ExistingDriver_DeletesFromDatabase()
    {
        using var db = CreateDbContext();

        var result = await AdminDriverEndpoints.DeleteDriver(2, db);
        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var deleted = await db.Drivers.FindAsync(2);
        Assert.Null(deleted);
    }

    [Fact]
    public async Task DeleteDriver_NonExistingDriver_ReturnsNotFound()
    {
        using var db = CreateDbContext();

        var result = await AdminDriverEndpoints.DeleteDriver(999, db);
        var notFoundResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, notFoundResult.StatusCode);
    }
}

