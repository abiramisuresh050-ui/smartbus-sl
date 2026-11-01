using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartBus.Application.Features.AdminAuth.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Authentication;
using SmartBus.Infrastructure.Data;
using Xunit;

namespace SmartBus.Tests;

public class AdminAuthTests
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

    [Fact]
    public void GenerateToken_ProducesValidJwtWithExpectedAdminClaims()
    {
        // Arrange
        var configuration = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(configuration);

        var admin = new Admin
        {
            Id = 42,
            Username = "superadmin",
            Email = "super@smartbus.lk",
            FullName = "Super Admin",
            Role = "Admin",
            IsActive = true
        };

        // Act
        var token = generator.GenerateToken(admin);

        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        Assert.Equal("SmartBusAPI", jwt.Issuer);
        Assert.Contains(jwt.Audiences, a => a == "SmartBusClient");

        var roleClaim = jwt.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role || c.Type == "role");
        Assert.NotNull(roleClaim);
        Assert.Equal("Admin", roleClaim.Value);

        var nameIdClaim = jwt.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier || c.Type == "nameid");
        Assert.NotNull(nameIdClaim);
        Assert.Equal("42", nameIdClaim.Value);
    }

    [Fact]
    public async Task AdminLogin_ValidCredentials_VerifiesPasswordAndGeneratesToken()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new SmartBusDbContext(options);
        var configuration = CreateTestConfiguration();
        var generator = new JwtTokenGenerator(configuration);

        var passwordHash = BCrypt.Net.BCrypt.HashPassword("AdminSecretPassword!");
        var admin = new Admin
        {
            Username = "admin_user",
            Email = "admin@test.lk",
            PasswordHash = passwordHash,
            FullName = "Test Admin",
            Role = "Admin",
            IsActive = true
        };

        await context.Admins.AddAsync(admin);
        await context.SaveChangesAsync();

        // Act - Simulate login logic
        var loginRequest = new AdminLoginRequest
        {
            UsernameOrEmail = "admin_user",
            Password = "AdminSecretPassword!"
        };

        var matchedAdmin = await context.Admins.FirstOrDefaultAsync(a =>
            a.Username.ToLower() == loginRequest.UsernameOrEmail.ToLower());

        Assert.NotNull(matchedAdmin);
        var passwordMatches = BCrypt.Net.BCrypt.Verify(loginRequest.Password, matchedAdmin.PasswordHash);
        Assert.True(passwordMatches);

        var token = generator.GenerateToken(matchedAdmin);
        Assert.NotEmpty(token);
    }

    [Fact]
    public async Task AdminLogin_InvalidPassword_FailsVerification()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new SmartBusDbContext(options);

        var passwordHash = BCrypt.Net.BCrypt.HashPassword("CorrectPassword123!");
        var admin = new Admin
        {
            Username = "security_officer",
            Email = "sec@test.lk",
            PasswordHash = passwordHash,
            Role = "Admin",
            IsActive = true
        };

        await context.Admins.AddAsync(admin);
        await context.SaveChangesAsync();

        // Act
        var passwordMatches = BCrypt.Net.BCrypt.Verify("WrongPassword!", admin.PasswordHash);

        // Assert
        Assert.False(passwordMatches);
    }
}

