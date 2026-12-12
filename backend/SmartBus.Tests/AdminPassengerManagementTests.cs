using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.PassengerManagement.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class AdminPassengerManagementTests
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

        var passenger1 = new Passenger
        {
            Id = 1,
            FullName = "Kasun Jayasuriya",
            Email = "kasun@gmail.com",
            PhoneNumber = "+94771239999",
            NicNumber = "199201234567",
            PasswordHash = "hashed_pass",
            WalletBalance = 1500.00m,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-10)
        };

        var passenger2 = new Passenger
        {
            Id = 2,
            FullName = "Nadeeka Fernando",
            Email = "nadeeka@gmail.com",
            PhoneNumber = "+94778881111",
            NicNumber = "199455667788",
            PasswordHash = "hashed_pass",
            WalletBalance = 500.00m,
            IsActive = false,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-5)
        };

        context.Passengers.AddRange(passenger1, passenger2);

        // Seed a ticket for Passenger 1
        var ticket = new Ticket
        {
            Id = 101,
            TicketNumber = "TKT-20261102-0001",
            PassengerId = 1,
            RouteId = "ROUTE-750",
            TicketType = "SingleRide",
            FareAmount = 145.00m,
            Status = "Active",
            QrPayload = "QR-DATA",
            PurchasedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddHours(2)
        };
        context.Tickets.Add(ticket);

        // Seed a wallet transaction for Passenger 1
        var tx = new WalletTransaction
        {
            Id = 201,
            PassengerId = 1,
            Amount = 1500.00m,
            BalanceAfter = 1500.00m,
            Type = "TopUp",
            Description = "Initial digital wallet top-up",
            ReferenceNumber = "TOP-0001",
            CreatedAtUtc = DateTime.UtcNow.AddDays(-10)
        };
        context.WalletTransactions.Add(tx);

        context.SaveChanges();
        return context;
    }

    private ClaimsPrincipal CreateAdminPrincipal(string adminName = "super_admin")
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, adminName),
            new Claim(ClaimTypes.Role, "Admin")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAdminAuth"));
    }

    [Fact]
    public async Task GetAllPassengers_ReturnsAllRegisteredPassengers()
    {
        using var db = CreateDbContext();

        var result = await AdminPassengerEndpoints.GetAllPassengers(db);

        var okResult = Assert.IsType<Ok<List<AdminPassengerDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Count);
    }

    [Fact]
    public async Task GetAllPassengers_WithSearch_FiltersByNameAndPhone()
    {
        using var db = CreateDbContext();

        var result = await AdminPassengerEndpoints.GetAllPassengers(db, search: "Kasun");

        var okResult = Assert.IsType<Ok<List<AdminPassengerDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("Kasun Jayasuriya", okResult.Value[0].FullName);
    }

    [Fact]
    public async Task GetAllPassengers_WithStatusFilter_ReturnsOnlyActiveOrInactive()
    {
        using var db = CreateDbContext();

        var resultActive = await AdminPassengerEndpoints.GetAllPassengers(db, status: "active");
        var okActive = Assert.IsType<Ok<List<AdminPassengerDto>>>(resultActive);
        Assert.Single(okActive.Value!);
        Assert.Equal(1, okActive.Value![0].Id);

        var resultInactive = await AdminPassengerEndpoints.GetAllPassengers(db, status: "inactive");
        var okInactive = Assert.IsType<Ok<List<AdminPassengerDto>>>(resultInactive);
        Assert.Single(okInactive.Value!);
        Assert.Equal(2, okInactive.Value![0].Id);
    }

    [Fact]
    public async Task GetPassengerStats_CalculatesTotalsAndWalletPool()
    {
        using var db = CreateDbContext();

        var result = await AdminPassengerEndpoints.GetPassengerStats(db);

        var okResult = Assert.IsType<Ok<PassengerManagementStatsDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.TotalRegisteredPassengers);
        Assert.Equal(1, okResult.Value.ActivePassengers);
        Assert.Equal(1, okResult.Value.InactivePassengers);
        Assert.Equal(2000.00m, okResult.Value.TotalWalletPoolLkr); // 1500 + 500
        Assert.Equal(1, okResult.Value.TotalTicketsPurchased);
    }

    [Fact]
    public async Task GetPassengerById_ReturnsDetailWithTicketsAndLedger()
    {
        using var db = CreateDbContext();

        var result = await AdminPassengerEndpoints.GetPassengerById(1, db);

        var okResult = Assert.IsType<Ok<AdminPassengerDetailDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("Kasun Jayasuriya", okResult.Value.Passenger.FullName);
        Assert.Single(okResult.Value.RecentTickets);
        Assert.Equal("TKT-20261102-0001", okResult.Value.RecentTickets[0].TicketNumber);
        Assert.Single(okResult.Value.RecentWalletTransactions);
        Assert.Equal(1500.00m, okResult.Value.RecentWalletTransactions[0].Amount);
    }

    [Fact]
    public async Task TogglePassengerStatus_SwitchesActiveState()
    {
        using var db = CreateDbContext();

        var result = await AdminPassengerEndpoints.TogglePassengerStatus(1, db);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var updated = await db.Passengers.FindAsync(1);
        Assert.NotNull(updated);
        Assert.False(updated.IsActive); // Was true, now false
    }

    [Fact]
    public async Task AdjustPassengerWallet_PositiveCredit_IncreasesBalanceAndLogsTransaction()
    {
        using var db = CreateDbContext();
        var admin = CreateAdminPrincipal("dispatcher_sarath");

        var request = new AdjustPassengerWalletRequest
        {
            Amount = 300.00m,
            TransactionType = "CourtesyCredit",
            Reason = "Route 750 heavy rain delay goodwill credit"
        };

        var result = await AdminPassengerEndpoints.AdjustPassengerWallet(1, request, db, admin);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var passenger = await db.Passengers.FindAsync(1);
        Assert.NotNull(passenger);
        Assert.Equal(1800.00m, passenger.WalletBalance); // 1500 + 300

        var tx = await db.WalletTransactions
            .Where(t => t.PassengerId == 1 && t.Type == "CourtesyCredit")
            .FirstOrDefaultAsync();
        Assert.NotNull(tx);
        Assert.Equal(300.00m, tx.Amount);
        Assert.Equal(1800.00m, tx.BalanceAfter);
        Assert.Contains("dispatcher_sarath", tx.Description);
    }

    [Fact]
    public async Task AdjustPassengerWallet_NegativeDebitExceedingBalance_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var admin = CreateAdminPrincipal();

        var request = new AdjustPassengerWalletRequest
        {
            Amount = -2500.00m, // Current is 1500, cannot debit 2500
            Reason = "Administrative clawback"
        };

        var result = await AdminPassengerEndpoints.AdjustPassengerWallet(1, request, db, admin);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);

        var passenger = await db.Passengers.FindAsync(1);
        Assert.Equal(1500.00m, passenger!.WalletBalance);
    }
}

