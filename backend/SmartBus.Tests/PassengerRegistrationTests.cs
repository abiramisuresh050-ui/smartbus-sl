using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.PassengerAuth.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Authentication;
using SmartBus.Infrastructure.Data;
using Xunit;

namespace SmartBus.Tests;

public class PassengerRegistrationTests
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

        // Seed an existing passenger for duplicate checking
        context.Passengers.Add(new Passenger
        {
            Id = 1,
            FullName = "Existing Commuter",
            Email = "existing@smartbus.lk",
            PhoneNumber = "0771234567",
            NicNumber = "199012345678",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("SecretPassword123!"),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });

        context.SaveChanges();
        return context;
    }

    [Fact]
    public void GenerateToken_Passenger_ProducesValidJwtWithPassengerRole()
    {
        var configuration = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(configuration);

        var passenger = new Passenger
        {
            Id = 42,
            FullName = "Amara Gunawardena",
            Email = "amara@example.com",
            PhoneNumber = "0712345678",
            NicNumber = "199412345678"
        };

        var token = generator.GenerateToken(passenger);

        Assert.NotNull(token);
        Assert.NotEmpty(token);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        Assert.Equal("SmartBusAPI", jwt.Issuer);
        Assert.Contains(jwt.Audiences, a => a == "SmartBusClient");

        var roleClaim = jwt.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role || c.Type == "role");
        Assert.NotNull(roleClaim);
        Assert.Equal("Passenger", roleClaim.Value);

        var phoneClaim = jwt.Claims.FirstOrDefault(c => c.Type == "phone_number");
        Assert.NotNull(phoneClaim);
        Assert.Equal("0712345678", phoneClaim.Value);
    }

    [Fact]
    public async Task RegisterPassenger_ValidRequest_CreatesAccountAndReturnsCreated()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new RegisterPassengerRequest
        {
            FullName = "Kasun Madushanka",
            Email = "kasun.m@gmail.com",
            PhoneNumber = "0779988776",
            Password = "MySecurePassword2026!",
            NicNumber = "199512345678"
        };

        var result = await PassengerAuthEndpoints.RegisterPassenger(request, db, generator, config);

        var createdResult = Assert.IsType<Created<PassengerRegistrationResponse>>(result);
        Assert.NotNull(createdResult.Value);
        Assert.NotEmpty(createdResult.Value.Token);
        Assert.Equal("Kasun Madushanka", createdResult.Value.Passenger.FullName);
        Assert.Equal("kasun.m@gmail.com", createdResult.Value.Passenger.Email);
        Assert.Equal("0779988776", createdResult.Value.Passenger.PhoneNumber);
        Assert.True(createdResult.Value.Passenger.IsActive);

        // Verify in database
        var saved = await db.Passengers.FirstOrDefaultAsync(p => p.Email == "kasun.m@gmail.com");
        Assert.NotNull(saved);
        Assert.True(BCrypt.Net.BCrypt.Verify("MySecurePassword2026!", saved.PasswordHash));
    }

    [Fact]
    public async Task RegisterPassenger_MissingFullName_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new RegisterPassengerRequest
        {
            FullName = "",
            Email = "test@example.com",
            PhoneNumber = "0770000000",
            Password = "ValidPassword123!"
        };

        var result = await PassengerAuthEndpoints.RegisterPassenger(request, db, generator, config);

        var badRequestResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task RegisterPassenger_InvalidEmailFormat_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new RegisterPassengerRequest
        {
            FullName = "Invalid Email User",
            Email = "not-an-email-address",
            PhoneNumber = "0770000000",
            Password = "ValidPassword123!"
        };

        var result = await PassengerAuthEndpoints.RegisterPassenger(request, db, generator, config);

        var badRequestResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task RegisterPassenger_MissingPhoneNumber_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new RegisterPassengerRequest
        {
            FullName = "No Phone User",
            Email = "phone_missing@test.com",
            PhoneNumber = "",
            Password = "ValidPassword123!"
        };

        var result = await PassengerAuthEndpoints.RegisterPassenger(request, db, generator, config);

        var badRequestResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task RegisterPassenger_PasswordUnder6Chars_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new RegisterPassengerRequest
        {
            FullName = "Short Pass User",
            Email = "shortpass@test.com",
            PhoneNumber = "0772223334",
            Password = "123" // Under 6 characters
        };

        var result = await PassengerAuthEndpoints.RegisterPassenger(request, db, generator, config);

        var badRequestResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task RegisterPassenger_DuplicateEmail_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new RegisterPassengerRequest
        {
            FullName = "Duplicate Email User",
            Email = "existing@smartbus.lk", // already in DB
            PhoneNumber = "0779999999",
            Password = "ValidPassword123!"
        };

        var result = await PassengerAuthEndpoints.RegisterPassenger(request, db, generator, config);

        var conflictResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflictResult.StatusCode);
    }

    [Fact]
    public async Task RegisterPassenger_DuplicatePhone_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new RegisterPassengerRequest
        {
            FullName = "Duplicate Phone User",
            Email = "new_unique_email@test.com",
            PhoneNumber = "0771234567", // already in DB
            Password = "ValidPassword123!"
        };

        var result = await PassengerAuthEndpoints.RegisterPassenger(request, db, generator, config);

        var conflictResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflictResult.StatusCode);
    }

    [Fact]
    public async Task GetCurrentPassengerProfile_ValidSession_ReturnsProfileDto()
    {
        using var db = CreateDbContext();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Email, "existing@smartbus.lk"),
            new Claim(ClaimTypes.Role, "Passenger")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var result = await PassengerAuthEndpoints.GetCurrentPassengerProfile(principal, db);

        var okResult = Assert.IsType<Ok<PassengerProfileDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(1, okResult.Value.Id);
        Assert.Equal("Existing Commuter", okResult.Value.FullName);
        Assert.Equal("existing@smartbus.lk", okResult.Value.Email);
    }

    [Fact]
    public async Task LoginPassenger_ValidEmailAndPassword_ReturnsOkWithJwtTokenAndProfile()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new PassengerLoginRequest
        {
            Identifier = "existing@smartbus.lk",
            Password = "SecretPassword123!"
        };

        var result = await PassengerAuthEndpoints.LoginPassenger(request, db, generator, config);

        var okResult = Assert.IsType<Ok<PassengerLoginResponse>>(result);
        Assert.NotNull(okResult.Value);
        Assert.NotEmpty(okResult.Value.Token);
        Assert.Equal("Existing Commuter", okResult.Value.Passenger.FullName);
        Assert.Equal("existing@smartbus.lk", okResult.Value.Passenger.Email);

        // Verify LastLoginAtUtc was updated in DB
        var passengerInDb = await db.Passengers.FindAsync(1);
        Assert.NotNull(passengerInDb!.LastLoginAtUtc);
    }

    [Fact]
    public async Task LoginPassenger_ValidPhoneAndPassword_ReturnsOkWithJwtToken()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new PassengerLoginRequest
        {
            Identifier = "0771234567",
            Password = "SecretPassword123!"
        };

        var result = await PassengerAuthEndpoints.LoginPassenger(request, db, generator, config);

        var okResult = Assert.IsType<Ok<PassengerLoginResponse>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("0771234567", okResult.Value.Passenger.PhoneNumber);
    }

    [Fact]
    public async Task LoginPassenger_ValidNicAndPassword_ReturnsOkWithJwtToken()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new PassengerLoginRequest
        {
            Identifier = "199012345678",
            Password = "SecretPassword123!"
        };

        var result = await PassengerAuthEndpoints.LoginPassenger(request, db, generator, config);

        var okResult = Assert.IsType<Ok<PassengerLoginResponse>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("199012345678", okResult.Value.Passenger.NicNumber);
    }

    [Fact]
    public async Task LoginPassenger_InvalidPassword_Returns401Unauthorized()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new PassengerLoginRequest
        {
            Identifier = "existing@smartbus.lk",
            Password = "WrongPassword999!"
        };

        var result = await PassengerAuthEndpoints.LoginPassenger(request, db, generator, config);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
    }

    [Fact]
    public async Task LoginPassenger_NonExistentIdentifier_Returns401Unauthorized()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new PassengerLoginRequest
        {
            Identifier = "ghost@smartbus.lk",
            Password = "AnyPassword123!"
        };

        var result = await PassengerAuthEndpoints.LoginPassenger(request, db, generator, config);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
    }

    [Fact]
    public async Task LoginPassenger_InactiveAccount_Returns403Forbidden()
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        // Deactivate passenger
        var passenger = await db.Passengers.FindAsync(1);
        passenger!.IsActive = false;
        await db.SaveChangesAsync();

        var request = new PassengerLoginRequest
        {
            Identifier = "existing@smartbus.lk",
            Password = "SecretPassword123!"
        };

        var result = await PassengerAuthEndpoints.LoginPassenger(request, db, generator, config);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, statusResult.StatusCode);
    }

    [Theory]
    [InlineData("", "SecretPassword123!")]
    [InlineData("existing@smartbus.lk", "")]
    [InlineData(null, "SecretPassword123!")]
    public async Task LoginPassenger_MissingCredentials_Returns400BadRequest(string? identifier, string? password)
    {
        using var db = CreateDbContext();
        var config = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(config);

        var request = new PassengerLoginRequest
        {
            Identifier = identifier!,
            Password = password!
        };

        var result = await PassengerAuthEndpoints.LoginPassenger(request, db, generator, config);

        var badRequestResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public void LogoutPassenger_ValidClaims_ReturnsOkWithMessage()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "Kasun Madushanka"),
            new Claim(ClaimTypes.Role, "Passenger")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var result = PassengerAuthEndpoints.LogoutPassenger(principal);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
    }
}

