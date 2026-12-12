using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.DriverAuth.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Authentication;
using SmartBus.Infrastructure.Data;
using Xunit;

namespace SmartBus.Tests;

public class DriverAuthTests
{
    private IConfiguration CreateTestConfiguration()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:SecretKey"] = "SmartBusSLSuperSecretKey2026SecureTokenSigningKey!",
            ["Jwt:Issuer"] = "SmartBusAPI",
            ["Jwt:Audience"] = "SmartBusClient",
            ["Jwt:ExpiryMinutes"] = "60"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed Route 750
        var route = new Route
        {
            RouteId = "ROUTE-750",
            RouteNumber = "750",
            Origin = "Colombo Fort",
            Destination = "Athurugiriya",
            TotalDistanceKm = 21.50m
        };
        context.Routes.Add(route);

        // Seed Bus
        var bus = new Bus
        {
            BusId = "BUS-750-01",
            RegistrationNumber = "ND-4521",
            Model = "Ashok Leyland Viking",
            Capacity = 54,
            IsActive = true,
            CurrentRouteId = "ROUTE-750"
        };
        context.Buses.Add(bus);

        // Seed Drivers
        var passwordHash = BCrypt.Net.BCrypt.HashPassword("Driver@123");

        var driver1 = new Driver
        {
            Id = 1,
            DriverNumber = "DRV-750-01",
            FullName = "Kamal Silva",
            NicNumber = "198214502391",
            LicenseNumber = "B3456789",
            ContactNumber = "+94771234567",
            Email = "kamal.silva@smartbus.lk",
            PasswordHash = passwordHash,
            IsActive = true,
            AssignedBusId = "BUS-750-01",
            CreatedAtUtc = DateTime.UtcNow
        };

        var driver2 = new Driver
        {
            Id = 2,
            DriverNumber = "DRV-750-02",
            FullName = "Nimal Fernando",
            NicNumber = "198829304122",
            LicenseNumber = "B9876543",
            ContactNumber = "+94719876543",
            Email = "nimal.fernando@smartbus.lk",
            PasswordHash = passwordHash,
            IsActive = false, // Inactive
            AssignedBusId = null,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Drivers.AddRange(driver1, driver2);
        context.SaveChanges();

        return context;
    }

    [Fact]
    public void GenerateToken_Driver_ProducesValidJwtWithDriverRoleAndClaims()
    {
        var configuration = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(configuration);

        var driver = new Driver
        {
            Id = 5,
            DriverNumber = "DRV-750-05",
            FullName = "Anura Bandara",
            NicNumber = "199212345678",
            LicenseNumber = "B7766554",
            ContactNumber = "+94701234567",
            Email = "anura@smartbus.lk",
            AssignedBusId = "BUS-750-01"
        };

        var token = generator.GenerateToken(driver);

        Assert.NotNull(token);
        Assert.NotEmpty(token);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        Assert.Equal("SmartBusAPI", jwt.Issuer);
        Assert.Contains(jwt.Audiences, a => a == "SmartBusClient");

        // Role claim check
        var roleClaim = jwt.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role || c.Type == "role");
        Assert.NotNull(roleClaim);
        Assert.Equal("Driver", roleClaim.Value);

        // DriverNumber claim check
        var driverNoClaim = jwt.Claims.FirstOrDefault(c => c.Type == "driver_number");
        Assert.NotNull(driverNoClaim);
        Assert.Equal("DRV-750-05", driverNoClaim.Value);

        // NameIdentifier claim check
        var idClaim = jwt.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier || c.Type == "nameid");
        Assert.NotNull(idClaim);
        Assert.Equal("5", idClaim.Value);
    }

    [Fact]
    public async Task LoginDriver_WithDriverNumber_ReturnsSuccessAndToken()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new DriverLoginRequest
        {
            Identifier = "DRV-750-01",
            Password = "Driver@123"
        };

        var result = await DriverAuthEndpoints.LoginDriver(request, db, generator, config);

        var okResult = Assert.IsType<Ok<DriverLoginResponse>>(result);
        Assert.NotNull(okResult.Value);
        Assert.NotEmpty(okResult.Value.Token);
        Assert.Equal("Kamal Silva", okResult.Value.Driver.FullName);
        Assert.Equal("DRV-750-01", okResult.Value.Driver.DriverNumber);
        Assert.Equal("BUS-750-01", okResult.Value.Driver.AssignedBusId);
        Assert.Equal("ND-4521", okResult.Value.Driver.AssignedBusRegistration);
        Assert.Equal("ROUTE-750", okResult.Value.Driver.AssignedRouteId);
        Assert.Equal("Colombo Fort - Athurugiriya", okResult.Value.Driver.AssignedRouteName);
    }

    [Fact]
    public async Task LoginDriver_WithNicNumber_ReturnsSuccess()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new DriverLoginRequest
        {
            Identifier = "198214502391", // Kamal's NIC
            Password = "Driver@123"
        };

        var result = await DriverAuthEndpoints.LoginDriver(request, db, generator, config);

        var okResult = Assert.IsType<Ok<DriverLoginResponse>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("Kamal Silva", okResult.Value.Driver.FullName);
    }

    [Fact]
    public async Task LoginDriver_WithEmail_ReturnsSuccess()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new DriverLoginRequest
        {
            Identifier = "kamal.silva@smartbus.lk",
            Password = "Driver@123"
        };

        var result = await DriverAuthEndpoints.LoginDriver(request, db, generator, config);

        var okResult = Assert.IsType<Ok<DriverLoginResponse>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("DRV-750-01", okResult.Value.Driver.DriverNumber);
    }

    [Fact]
    public async Task LoginDriver_InvalidPassword_ReturnsUnauthorized()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new DriverLoginRequest
        {
            Identifier = "DRV-750-01",
            Password = "WrongPassword!"
        };

        var result = await DriverAuthEndpoints.LoginDriver(request, db, generator, config);

        var statusCodeResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task LoginDriver_InactiveDriver_ReturnsForbidden()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new DriverLoginRequest
        {
            Identifier = "DRV-750-02", // Nimal is inactive
            Password = "Driver@123"
        };

        var result = await DriverAuthEndpoints.LoginDriver(request, db, generator, config);

        var statusCodeResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task GetDriverProfile_AuthenticatedDriver_ReturnsFullContext()
    {
        using var db = CreateDbContext();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "DRV-750-01"),
            new Claim(ClaimTypes.Role, "Driver")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var result = await DriverAuthEndpoints.GetDriverProfile(principal, db);

        var okResult = Assert.IsType<Ok<DriverProfileDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("Kamal Silva", okResult.Value.FullName);
        Assert.Equal("BUS-750-01", okResult.Value.AssignedBusId);
        Assert.Equal("ND-4521", okResult.Value.AssignedBusRegistration);
    }

    [Fact]
    public void LogoutDriver_ReturnsSuccessResult()
    {
        var claims = new[]
        {
            new Claim("driver_number", "DRV-750-01"),
            new Claim(ClaimTypes.Role, "Driver")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var result = DriverAuthEndpoints.LogoutDriver(principal);

        var statusCodeResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task ChangeDriverPassword_ValidRequest_UpdatesPasswordSuccessfully()
    {
        using var db = CreateDbContext();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Role, "Driver")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var request = new DriverChangePasswordRequest
        {
            CurrentPassword = "Driver@123",
            NewPassword = "NewSecretPassword2026!"
        };

        var result = await DriverAuthEndpoints.ChangeDriverPassword(request, principal, db);

        var statusCodeResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusCodeResult.StatusCode);

        // Verify password was updated in DB
        var driver = await db.Drivers.FindAsync(1);
        Assert.NotNull(driver);
        Assert.True(BCrypt.Net.BCrypt.Verify("NewSecretPassword2026!", driver.PasswordHash));
    }

    [Fact]
    public async Task ChangeDriverPassword_IncorrectCurrentPassword_ReturnsBadRequest()
    {
        using var db = CreateDbContext();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Role, "Driver")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var request = new DriverChangePasswordRequest
        {
            CurrentPassword = "WrongCurrentPassword!",
            NewPassword = "NewSecretPassword2026!"
        };

        var result = await DriverAuthEndpoints.ChangeDriverPassword(request, principal, db);

        var statusCodeResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task ChangeDriverPassword_ClearsMustChangePasswordFlag()
    {
        using var db = CreateDbContext();

        var driver = await db.Drivers.FindAsync(1);
        Assert.NotNull(driver);
        driver.MustChangePassword = true;
        await db.SaveChangesAsync();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Role, "Driver")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var request = new DriverChangePasswordRequest
        {
            CurrentPassword = "Driver@123",
            NewPassword = "NewPermanentPassword123!"
        };

        var result = await DriverAuthEndpoints.ChangeDriverPassword(request, principal, db);
        var statusCodeResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusCodeResult.StatusCode);

        var updatedDriver = await db.Drivers.FindAsync(1);
        Assert.NotNull(updatedDriver);
        Assert.False(updatedDriver.MustChangePassword);
    }
}

