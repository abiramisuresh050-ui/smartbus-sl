using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.AdminAuth.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;

namespace SmartBus.Tests;

public class AdminProfileTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        var admin1 = new Admin
        {
            Id = 1,
            Username = "admin_super",
            Email = "admin@smartbus.lk",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@Pass123"),
            FullName = "Super Administrator",
            Role = "Admin",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var admin2 = new Admin
        {
            Id = 2,
            Username = "admin_fleet",
            Email = "fleetops@smartbus.lk",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Fleet@Pass123"),
            FullName = "Fleet Operations Lead",
            Role = "Admin",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Admins.AddRange(admin1, admin2);
        context.SaveChanges();

        return context;
    }

    private ClaimsPrincipal CreateAdminPrincipal(int adminId = 1)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, adminId.ToString()),
            new Claim(ClaimTypes.Role, "Admin")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAdminAuth"));
    }

    [Fact]
    public async Task GetAdminProfile_ReturnsAdminDetails()
    {
        using var db = CreateDbContext();
        var adminPrincipal = CreateAdminPrincipal(1);

        var result = await AdminProfileEndpoints.GetAdminProfile(adminPrincipal, db);

        var okResult = Assert.IsType<Ok<AdminProfileDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(1, okResult.Value.Id);
        Assert.Equal("admin_super", okResult.Value.Username);
        Assert.Equal("admin@smartbus.lk", okResult.Value.Email);
        Assert.Equal("Super Administrator", okResult.Value.FullName);
    }

    [Fact]
    public async Task UpdateAdminProfile_ValidRequest_UpdatesFullNameAndEmail()
    {
        using var db = CreateDbContext();
        var adminPrincipal = CreateAdminPrincipal(1);

        var request = new UpdateAdminProfileRequest
        {
            FullName = "Super Administrator Chief",
            Email = "chief.admin@smartbus.lk"
        };

        var result = await AdminProfileEndpoints.UpdateAdminProfile(request, adminPrincipal, db);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var updatedAdmin = await db.Admins.FindAsync(1);
        Assert.NotNull(updatedAdmin);
        Assert.Equal("Super Administrator Chief", updatedAdmin.FullName);
        Assert.Equal("chief.admin@smartbus.lk", updatedAdmin.Email);
    }

    [Fact]
    public async Task UpdateAdminProfile_DuplicateEmail_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var adminPrincipal = CreateAdminPrincipal(1);

        var request = new UpdateAdminProfileRequest
        {
            FullName = "Super Administrator",
            Email = "fleetops@smartbus.lk" // Already used by Admin 2
        };

        var result = await AdminProfileEndpoints.UpdateAdminProfile(request, adminPrincipal, db);

        var conflict = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task UpdateAdminProfile_InvalidEmail_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var adminPrincipal = CreateAdminPrincipal(1);

        var request = new UpdateAdminProfileRequest
        {
            FullName = "Super Administrator",
            Email = "not-an-email"
        };

        var result = await AdminProfileEndpoints.UpdateAdminProfile(request, adminPrincipal, db);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task ChangeAdminPassword_ValidCredentials_UpdatesPasswordHash()
    {
        using var db = CreateDbContext();
        var adminPrincipal = CreateAdminPrincipal(1);

        var request = new AdminChangePasswordRequest
        {
            CurrentPassword = "Admin@Pass123",
            NewPassword = "NewSecretPassword2026!"
        };

        var result = await AdminProfileEndpoints.ChangeAdminPassword(request, adminPrincipal, db);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var updatedAdmin = await db.Admins.FindAsync(1);
        Assert.NotNull(updatedAdmin);
        Assert.True(BCrypt.Net.BCrypt.Verify("NewSecretPassword2026!", updatedAdmin.PasswordHash));
    }

    [Fact]
    public async Task ChangeAdminPassword_WrongCurrentPassword_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var adminPrincipal = CreateAdminPrincipal(1);

        var request = new AdminChangePasswordRequest
        {
            CurrentPassword = "WrongPassword999",
            NewPassword = "NewSecretPassword2026!"
        };

        var result = await AdminProfileEndpoints.ChangeAdminPassword(request, adminPrincipal, db);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task ChangeAdminPassword_ShortNewPassword_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var adminPrincipal = CreateAdminPrincipal(1);

        var request = new AdminChangePasswordRequest
        {
            CurrentPassword = "Admin@Pass123",
            NewPassword = "123"
        };

        var result = await AdminProfileEndpoints.ChangeAdminPassword(request, adminPrincipal, db);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }
}

