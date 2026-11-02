using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.PassengerAuth.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;

namespace SmartBus.Tests;

public class PassengerProfileTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        var passenger1 = new Passenger
        {
            Id = 1,
            FullName = "Kasun Jayasuriya",
            Email = "kasun@gmail.com",
            PhoneNumber = "+94771239999",
            NicNumber = "199201234567",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Passenger@123"),
            WalletBalance = 1500.00m,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var passenger2 = new Passenger
        {
            Id = 2,
            FullName = "Nadeeka Fernando",
            Email = "nadeeka@gmail.com",
            PhoneNumber = "+94778881111",
            NicNumber = "199455667788",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Nadeeka@123"),
            WalletBalance = 500.00m,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Passengers.AddRange(passenger1, passenger2);
        context.SaveChanges();

        return context;
    }

    private ClaimsPrincipal CreatePassengerPrincipal(int passengerId = 1)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, passengerId.ToString()),
            new Claim(ClaimTypes.Role, "Passenger")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestPassengerAuth"));
    }

    [Fact]
    public async Task GetPassengerProfile_ReturnsPassengerDetails()
    {
        using var db = CreateDbContext();
        var passenger = CreatePassengerPrincipal(1);

        var result = await PassengerProfileEndpoints.GetPassengerProfile(passenger, db);

        var okResult = Assert.IsType<Ok<PassengerProfileDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(1, okResult.Value.Id);
        Assert.Equal("Kasun Jayasuriya", okResult.Value.FullName);
        Assert.Equal("kasun@gmail.com", okResult.Value.Email);
        Assert.Equal("+94771239999", okResult.Value.PhoneNumber);
        Assert.Equal(1500.00m, okResult.Value.WalletBalance);
    }

    [Fact]
    public async Task UpdatePassengerProfile_ValidRequest_UpdatesFullNamePhoneAndEmail()
    {
        using var db = CreateDbContext();
        var passenger = CreatePassengerPrincipal(1);

        var request = new UpdatePassengerProfileRequest
        {
            FullName = "Kasun M. Jayasuriya",
            PhoneNumber = "+94779998888",
            Email = "kasun.updated@gmail.com",
            NicNumber = "199201234567"
        };

        var result = await PassengerProfileEndpoints.UpdatePassengerProfile(request, passenger, db);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var updated = await db.Passengers.FindAsync(1);
        Assert.NotNull(updated);
        Assert.Equal("Kasun M. Jayasuriya", updated.FullName);
        Assert.Equal("+94779998888", updated.PhoneNumber);
        Assert.Equal("kasun.updated@gmail.com", updated.Email);
        Assert.NotNull(updated.UpdatedAtUtc);
    }

    [Fact]
    public async Task UpdatePassengerProfile_ShortPhone_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var passenger = CreatePassengerPrincipal(1);

        var request = new UpdatePassengerProfileRequest
        {
            FullName = "Kasun Jayasuriya",
            PhoneNumber = "1234"
        };

        var result = await PassengerProfileEndpoints.UpdatePassengerProfile(request, passenger, db);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task UpdatePassengerProfile_DuplicateEmail_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var passenger = CreatePassengerPrincipal(1);

        var request = new UpdatePassengerProfileRequest
        {
            FullName = "Kasun Jayasuriya",
            PhoneNumber = "+94771239999",
            Email = "nadeeka@gmail.com" // Already taken by passenger 2
        };

        var result = await PassengerProfileEndpoints.UpdatePassengerProfile(request, passenger, db);

        var conflict = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task ChangePassengerPassword_ValidCredentials_UpdatesPasswordHash()
    {
        using var db = CreateDbContext();
        var passenger = CreatePassengerPrincipal(1);

        var request = new PassengerChangePasswordRequest
        {
            CurrentPassword = "Passenger@123",
            NewPassword = "CommuterNewPass2026!"
        };

        var result = await PassengerProfileEndpoints.ChangePassengerPassword(request, passenger, db);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var updated = await db.Passengers.FindAsync(1);
        Assert.NotNull(updated);
        Assert.True(BCrypt.Net.BCrypt.Verify("CommuterNewPass2026!", updated.PasswordHash));
    }

    [Fact]
    public async Task ChangePassengerPassword_WrongCurrentPassword_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var passenger = CreatePassengerPrincipal(1);

        var request = new PassengerChangePasswordRequest
        {
            CurrentPassword = "WrongPassword999",
            NewPassword = "CommuterNewPass2026!"
        };

        var result = await PassengerProfileEndpoints.ChangePassengerPassword(request, passenger, db);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task ChangePassengerPassword_ShortNewPassword_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var passenger = CreatePassengerPrincipal(1);

        var request = new PassengerChangePasswordRequest
        {
            CurrentPassword = "Passenger@123",
            NewPassword = "123"
        };

        var result = await PassengerProfileEndpoints.ChangePassengerPassword(request, passenger, db);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }
}

