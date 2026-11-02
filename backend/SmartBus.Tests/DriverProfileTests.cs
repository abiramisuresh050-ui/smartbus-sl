using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.DriverAuth.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class DriverProfileTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed Route 750
        var route750 = new Route
        {
            RouteId = "ROUTE-750",
            RouteNumber = "750",
            Origin = "Colombo Fort",
            Destination = "Athurugiriya",
            TotalDistanceKm = 22.0m,
            EstimatedDurationMin = 60,
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Routes.Add(route750);

        // Seed Bus
        var bus = new Bus
        {
            BusId = "BUS-750-01",
            RegistrationNumber = "WP-NB-8891",
            Capacity = 50,
            Model = "Ashok Leyland Viking",
            IsActive = true,
            CurrentRouteId = "ROUTE-750",
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Buses.Add(bus);

        // Seed Drivers
        var driver1 = new Driver
        {
            Id = 1,
            DriverNumber = "DRV-1001",
            FullName = "Sunil Perera",
            NicNumber = "198512345678",
            LicenseNumber = "B-883921",
            ContactNumber = "+94771234567",
            Email = "sunil.driver@smartbus.lk",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Driver@Pass123"),
            MustChangePassword = true,
            AssignedBusId = "BUS-750-01",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var driver2 = new Driver
        {
            Id = 2,
            DriverNumber = "DRV-1002",
            FullName = "Kamal Gunaratne",
            NicNumber = "198887654321",
            LicenseNumber = "B-994102",
            ContactNumber = "+94779876543",
            Email = "kamal.driver@smartbus.lk",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Kamal@Pass123"),
            MustChangePassword = false,
            AssignedBusId = "BUS-750-01",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Drivers.AddRange(driver1, driver2);
        context.SaveChanges();

        return context;
    }

    private ClaimsPrincipal CreateDriverPrincipal(int driverId = 1)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, driverId.ToString()),
            new Claim(ClaimTypes.Role, "Driver")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestDriverAuth"));
    }

    [Fact]
    public async Task GetDriverProfile_ReturnsDriverWithBusAndRoute()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);

        var result = await DriverProfileEndpoints.GetDriverProfile(driver, db);

        var okResult = Assert.IsType<Ok<DriverProfileDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(1, okResult.Value.Id);
        Assert.Equal("DRV-1001", okResult.Value.DriverNumber);
        Assert.Equal("Sunil Perera", okResult.Value.FullName);
        Assert.Equal("B-883921", okResult.Value.LicenseNumber);
        Assert.Equal("WP-NB-8891", okResult.Value.AssignedBusRegistration);
        Assert.Equal("750", okResult.Value.AssignedRouteNumber);
        Assert.Equal("Colombo Fort - Athurugiriya", okResult.Value.AssignedRouteName);
    }

    [Fact]
    public async Task UpdateDriverProfile_ValidRequest_UpdatesContactNumberAndEmail()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);

        var request = new UpdateDriverProfileRequest
        {
            ContactNumber = "+94715558899",
            Email = "sunil.new@smartbus.lk"
        };

        var result = await DriverProfileEndpoints.UpdateDriverProfile(request, driver, db);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var updated = await db.Drivers.FindAsync(1);
        Assert.NotNull(updated);
        Assert.Equal("+94715558899", updated.ContactNumber);
        Assert.Equal("sunil.new@smartbus.lk", updated.Email);
        Assert.NotNull(updated.UpdatedAtUtc);
    }

    [Fact]
    public async Task UpdateDriverProfile_ShortContactNumber_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);

        var request = new UpdateDriverProfileRequest
        {
            ContactNumber = "12345"
        };

        var result = await DriverProfileEndpoints.UpdateDriverProfile(request, driver, db);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task UpdateDriverProfile_DuplicateEmail_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);

        var request = new UpdateDriverProfileRequest
        {
            ContactNumber = "+94715558899",
            Email = "kamal.driver@smartbus.lk" // Taken by driver 2
        };

        var result = await DriverProfileEndpoints.UpdateDriverProfile(request, driver, db);

        var conflict = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task ChangeDriverPassword_ValidCredentials_UpdatesPasswordHashAndClearsMustChangePassword()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);

        var request = new DriverChangePasswordRequest
        {
            CurrentPassword = "Driver@Pass123",
            NewPassword = "CaptainNewSecret2026!"
        };

        var result = await DriverProfileEndpoints.ChangeDriverPassword(request, driver, db);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var updated = await db.Drivers.FindAsync(1);
        Assert.NotNull(updated);
        Assert.False(updated.MustChangePassword);
        Assert.True(BCrypt.Net.BCrypt.Verify("CaptainNewSecret2026!", updated.PasswordHash));
    }

    [Fact]
    public async Task ChangeDriverPassword_IncorrectCurrentPassword_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);

        var request = new DriverChangePasswordRequest
        {
            CurrentPassword = "WrongPassword!",
            NewPassword = "CaptainNewSecret2026!"
        };

        var result = await DriverProfileEndpoints.ChangeDriverPassword(request, driver, db);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task ChangeDriverPassword_ShortNewPassword_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);

        var request = new DriverChangePasswordRequest
        {
            CurrentPassword = "Driver@Pass123",
            NewPassword = "123"
        };

        var result = await DriverProfileEndpoints.ChangeDriverPassword(request, driver, db);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }
}

