using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.PassengerManagement.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class AdminPassengerEndpoints
{
    public static IEndpointRouteBuilder MapAdminPassengerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/passengers")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Passenger & Commuter Management");

        group.MapGet("/", GetAllPassengers)
            .WithName("GetAllAdminPassengers")
            .WithSummary("Query registered transit passengers with search, NIC, and status filtering");

        group.MapGet("/stats", GetPassengerStats)
            .WithName("GetAdminPassengerStats")
            .WithSummary("Retrieve commuter aggregate metrics and wallet float pool");

        group.MapGet("/{id:int}", GetPassengerById)
            .WithName("GetAdminPassengerById")
            .WithSummary("Retrieve detailed commuter account, travel tickets, and wallet audit ledger");

        group.MapPatch("/{id:int}/toggle-status", TogglePassengerStatus)
            .WithName("ToggleAdminPassengerStatus")
            .WithSummary("Suspend or reactivate a passenger account");

        group.MapPost("/{id:int}/adjust-wallet", AdjustPassengerWallet)
            .WithName("AdjustAdminPassengerWallet")
            .WithSummary("Credit or debit commuter transit wallet with an administrative audit log");

        return app;
    }

    public static async Task<IResult> GetAllPassengers(
        IApplicationDbContext db,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null)
    {
        var query = db.Passengers
            .Include(p => p.Tickets)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.FullName.ToLower().Contains(term) ||
                p.Email.ToLower().Contains(term) ||
                p.PhoneNumber.ToLower().Contains(term) ||
                (p.NicNumber != null && p.NicNumber.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status) && status.ToLower() != "all")
        {
            var isActive = status.ToLower() == "active";
            query = query.Where(p => p.IsActive == isActive);
        }

        var passengers = await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new AdminPassengerDto
            {
                Id = p.Id,
                FullName = p.FullName,
                Email = p.Email,
                PhoneNumber = p.PhoneNumber,
                NicNumber = p.NicNumber,
                IsActive = p.IsActive,
                WalletBalance = p.WalletBalance,
                TotalTicketsPurchased = p.Tickets != null ? p.Tickets.Count : 0,
                CreatedAtUtc = p.CreatedAtUtc,
                LastLoginAtUtc = p.LastLoginAtUtc
            })
            .ToListAsync();

        return Results.Ok(passengers);
    }

    public static async Task<IResult> GetPassengerStats(IApplicationDbContext db)
    {
        var total = await db.Passengers.CountAsync();
        var active = await db.Passengers.CountAsync(p => p.IsActive);
        var inactive = total - active;
        var walletPool = await db.Passengers.SumAsync(p => p.WalletBalance);
        var totalTickets = await db.Tickets.CountAsync();

        var stats = new PassengerManagementStatsDto
        {
            TotalRegisteredPassengers = total,
            ActivePassengers = active,
            InactivePassengers = inactive,
            TotalWalletPoolLkr = walletPool,
            TotalTicketsPurchased = totalTickets
        };

        return Results.Ok(stats);
    }

    public static async Task<IResult> GetPassengerById(
        int id,
        IApplicationDbContext db)
    {
        var passenger = await db.Passengers
            .Include(p => p.Tickets)
                .ThenInclude(t => t.Route)
            .Include(p => p.WalletTransactions)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (passenger is null)
        {
            return Results.NotFound(new { message = $"Passenger with ID {id} not found." });
        }

        var dto = new AdminPassengerDto
        {
            Id = passenger.Id,
            FullName = passenger.FullName,
            Email = passenger.Email,
            PhoneNumber = passenger.PhoneNumber,
            NicNumber = passenger.NicNumber,
            IsActive = passenger.IsActive,
            WalletBalance = passenger.WalletBalance,
            TotalTicketsPurchased = passenger.Tickets.Count,
            CreatedAtUtc = passenger.CreatedAtUtc,
            LastLoginAtUtc = passenger.LastLoginAtUtc
        };

        var recentTickets = passenger.Tickets
            .OrderByDescending(t => t.PurchasedAtUtc)
            .Take(10)
            .Select(t => new PassengerTicketSummaryDto
            {
                Id = t.Id,
                TicketNumber = t.TicketNumber,
                RouteNumber = t.Route != null ? t.Route.RouteNumber : "N/A",
                Origin = t.Route != null ? t.Route.Origin : string.Empty,
                Destination = t.Route != null ? t.Route.Destination : string.Empty,
                TicketType = t.TicketType,
                FareAmount = t.FareAmount,
                Status = t.Status,
                PurchasedAtUtc = t.PurchasedAtUtc
            })
            .ToList();

        var recentTxs = passenger.WalletTransactions
            .OrderByDescending(tx => tx.CreatedAtUtc)
            .Take(10)
            .Select(tx => new PassengerWalletTxSummaryDto
            {
                Id = tx.Id,
                Amount = tx.Amount,
                BalanceAfter = tx.BalanceAfter,
                Type = tx.Type,
                Description = tx.Description,
                ReferenceNumber = tx.ReferenceNumber,
                CreatedAtUtc = tx.CreatedAtUtc
            })
            .ToList();

        var detail = new AdminPassengerDetailDto
        {
            Passenger = dto,
            RecentTickets = recentTickets,
            RecentWalletTransactions = recentTxs
        };

        return Results.Ok(detail);
    }

    public static async Task<IResult> TogglePassengerStatus(
        int id,
        IApplicationDbContext db)
    {
        var passenger = await db.Passengers.FirstOrDefaultAsync(p => p.Id == id);
        if (passenger is null)
        {
            return Results.NotFound(new { message = $"Passenger with ID {id} not found." });
        }

        passenger.IsActive = !passenger.IsActive;
        passenger.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();

        var statusLabel = passenger.IsActive ? "Activated" : "Suspended";
        return Results.Ok(new
        {
            message = $"Passenger {passenger.FullName} has been {statusLabel}.",
            passengerId = passenger.Id,
            isActive = passenger.IsActive
        });
    }

    public static async Task<IResult> AdjustPassengerWallet(
        int id,
        [FromBody] AdjustPassengerWalletRequest request,
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        if (request.Amount == 0)
        {
            return Results.BadRequest(new { message = "Adjustment amount cannot be zero." });
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return Results.BadRequest(new { message = "An administrative reason note is required." });
        }

        var passenger = await db.Passengers.FirstOrDefaultAsync(p => p.Id == id);
        if (passenger is null)
        {
            return Results.NotFound(new { message = $"Passenger with ID {id} not found." });
        }

        var newBalance = passenger.WalletBalance + request.Amount;
        if (newBalance < 0)
        {
            return Results.BadRequest(new
            {
                message = $"Cannot debit {Math.Abs(request.Amount):F2} LKR. Passenger current balance is only {passenger.WalletBalance:F2} LKR."
            });
        }

        var adminUsername = user.FindFirstValue(ClaimTypes.Name) ?? "Admin";
        var refNumber = $"ADJ-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
        var txType = string.IsNullOrWhiteSpace(request.TransactionType)
            ? (request.Amount > 0 ? "AdminAdjustment" : "Refund")
            : request.TransactionType;

        var transaction = new WalletTransaction
        {
            PassengerId = passenger.Id,
            Amount = request.Amount,
            BalanceAfter = newBalance,
            Type = txType,
            Description = $"[Admin: {adminUsername}] {request.Reason}",
            ReferenceNumber = refNumber,
            CreatedAtUtc = DateTime.UtcNow
        };

        passenger.WalletBalance = newBalance;
        passenger.UpdatedAtUtc = DateTime.UtcNow;

        db.WalletTransactions.Add(transaction);
        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = $"Wallet successfully adjusted by {request.Amount:+0.00;-0.00} LKR. New balance: {newBalance:F2} LKR.",
            passengerId = passenger.Id,
            walletBalance = newBalance,
            transactionId = transaction.Id,
            referenceNumber = refNumber
        });
    }
}

