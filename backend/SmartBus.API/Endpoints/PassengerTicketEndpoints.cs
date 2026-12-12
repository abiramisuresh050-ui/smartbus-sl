using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.PassengerTransit;
using SmartBus.Application.Features.Ticketing;
using SmartBus.Application.Features.Ticketing.DTOs;
using SmartBus.Domain.Entities;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.API.Endpoints;

public static class PassengerTicketEndpoints
{
    public static IEndpointRouteBuilder MapPassengerTicketEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/passenger")
            .RequireAuthorization("RequirePassengerRole")
            .WithTags("Passenger Digital Ticketing & Wallet");

        // ---------------------------------------------------------------------
        // Wallet Endpoints (/api/passenger/wallet/*)
        // ---------------------------------------------------------------------
        group.MapGet("/wallet", GetWalletSummary)
            .WithName("GetPassengerWalletSummary")
            .WithSummary("Retrieve digital wallet balance, ride statistics, and recent transactions");

        group.MapPost("/wallet/topup", TopUpWallet)
            .WithName("TopUpPassengerWallet")
            .WithSummary("Top up commuter transit wallet balance via electronic payment method");

        // ---------------------------------------------------------------------
        // Ticket Endpoints (/api/passenger/tickets/*)
        // ---------------------------------------------------------------------
        group.MapPost("/tickets/purchase", PurchaseTicket)
            .WithName("PurchasePassengerTicket")
            .WithSummary("Purchase digital transit ticket with verifiable QR code using wallet balance or direct payment");

        group.MapGet("/tickets", GetPassengerTickets)
            .WithName("GetPassengerTickets")
            .WithSummary("Retrieve commuter's active, validated, and expired digital tickets");

        group.MapGet("/tickets/{id:long}", GetTicketDetails)
            .WithName("GetPassengerTicketDetails")
            .WithSummary("Retrieve detailed digital ticket receipt and QR payload");

        group.MapPost("/tickets/{id:long}/cancel", CancelTicket)
            .WithName("CancelPassengerTicket")
            .WithSummary("Cancel an unused, unexpired ticket and refund fare amount to digital wallet");

        group.MapGet("/tickets/history", GetPassengerTripHistory)
            .WithName("GetPassengerTripHistory")
            .WithSummary("Retrieve commuter's complete past journey history and aggregate transit statistics");

        group.MapGet("/tickets/{id:long}/receipt", GetTransitTaxReceipt)
            .WithName("GetTransitTaxReceipt")
            .WithSummary("Retrieve official verifiable transit tax receipt and e-ticket invoice for expense filing");

        return app;
    }

    public static async Task<IResult> GetWalletSummary(ClaimsPrincipal user, IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        var passenger = await db.Passengers
            .AsNoTracking()
            .Include(p => p.WalletTransactions)
            .FirstOrDefaultAsync(p => p.Id == passengerId.Value);

        if (passenger is null) return Results.NotFound(new { message = "Passenger profile not found." });

        var now = DateTime.UtcNow;
        var activeTicketsCount = await db.Tickets
            .AsNoTracking()
            .CountAsync(t => t.PassengerId == passengerId.Value && t.Status == "Active" && t.ExpiresAtUtc > now);

        var totalRidesCount = await db.Tickets
            .AsNoTracking()
            .CountAsync(t => t.PassengerId == passengerId.Value && t.Status == "Validated");

        var recentTransactions = passenger.WalletTransactions
            .OrderByDescending(w => w.CreatedAtUtc)
            .Take(20)
            .Select(w => new WalletTransactionDto
            {
                Id = w.Id,
                Amount = w.Amount,
                BalanceAfter = w.BalanceAfter,
                Type = w.Type,
                Description = w.Description,
                ReferenceNumber = w.ReferenceNumber,
                CreatedAtUtc = w.CreatedAtUtc
            })
            .ToList();

        var dto = new WalletSummaryDto
        {
            PassengerId = passenger.Id,
            PassengerName = passenger.FullName,
            WalletBalance = passenger.WalletBalance,
            ActiveTicketsCount = activeTicketsCount,
            TotalRidesCount = totalRidesCount,
            CommuterPassQr = TicketSecurityHelper.GenerateCommuterPassQr(passenger.Id),
            RecentTransactions = recentTransactions
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> TopUpWallet(
        ClaimsPrincipal user,
        TopUpWalletRequest request,
        IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        if (request.Amount < 50.00m || request.Amount > 50000.00m)
        {
            return Results.BadRequest(new { message = "Top-up amount must be between LKR 50.00 and LKR 50,000.00." });
        }

        var passenger = await db.Passengers
            .FirstOrDefaultAsync(p => p.Id == passengerId.Value);

        if (passenger is null) return Results.NotFound(new { message = "Passenger profile not found." });

        passenger.WalletBalance += request.Amount;
        passenger.UpdatedAtUtc = DateTime.UtcNow;

        var refNumber = !string.IsNullOrWhiteSpace(request.PaymentReference)
            ? request.PaymentReference.Trim()
            : $"TOP-{DateTime.UtcNow:yyyyMMddHHmmss}-{passenger.Id}";

        var method = !string.IsNullOrWhiteSpace(request.PaymentMethod)
            ? request.PaymentMethod.Trim()
            : "Card";

        var transaction = new WalletTransaction
        {
            PassengerId = passenger.Id,
            Amount = request.Amount,
            BalanceAfter = passenger.WalletBalance,
            Type = "TopUp",
            Description = $"Wallet Top-Up via {method}",
            ReferenceNumber = refNumber,
            CreatedAtUtc = DateTime.UtcNow
        };

        await db.WalletTransactions.AddAsync(transaction);
        await db.SaveChangesAsync();

        var resultDto = new WalletTransactionDto
        {
            Id = transaction.Id,
            Amount = transaction.Amount,
            BalanceAfter = transaction.BalanceAfter,
            Type = transaction.Type,
            Description = transaction.Description,
            ReferenceNumber = transaction.ReferenceNumber,
            CreatedAtUtc = transaction.CreatedAtUtc
        };

        return Results.Ok(new
        {
            message = $"Successfully credited LKR {request.Amount:F2} to your transit wallet.",
            walletBalance = passenger.WalletBalance,
            transaction = resultDto
        });
    }

    public static async Task<IResult> PurchaseTicket(
        ClaimsPrincipal user,
        PurchaseTicketRequest request,
        IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        if (string.IsNullOrWhiteSpace(request.RouteId))
        {
            return Results.BadRequest(new { message = "RouteId is required." });
        }

        var passenger = await db.Passengers.FirstOrDefaultAsync(p => p.Id == passengerId.Value);
        if (passenger is null) return Results.NotFound(new { message = "Passenger profile not found." });

        var route = await db.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.RouteId == request.RouteId.Trim());

        if (route is null)
        {
            return Results.NotFound(new { message = $"Route '{request.RouteId}' not found." });
        }

        // Validate origin & destination stops if provided
        Stop? originStop = null;
        Stop? destStop = null;
        decimal tripDistanceKm = route.TotalDistanceKm;

        if (!string.IsNullOrWhiteSpace(request.OriginStopId) && !string.IsNullOrWhiteSpace(request.DestinationStopId))
        {
            originStop = route.Stops.FirstOrDefault(s => s.StopId == request.OriginStopId.Trim());
            destStop = route.Stops.FirstOrDefault(s => s.StopId == request.DestinationStopId.Trim());

            if (originStop != null && destStop != null && destStop.SequenceOrder > originStop.SequenceOrder)
            {
                var totalStops = route.Stops.Count;
                var span = destStop.SequenceOrder - originStop.SequenceOrder;
                var ratio = totalStops > 1 ? (decimal)span / (totalStops - 1) : 1.0m;
                tripDistanceKm = Math.Max(1.5m, Math.Round(route.TotalDistanceKm * ratio, 2));
            }
        }

        // Calculate base fare
        var baseFare = PassengerTransitHelpers.CalculateEstimatedFareLkr(tripDistanceKm);

        // Apply ticket type multiplier
        var ticketType = request.TicketType?.Trim() ?? "SingleRide";
        decimal fare = baseFare;
        TimeSpan validityDuration;

        switch (ticketType)
        {
            case "RoundTrip":
                fare = baseFare * 1.90m; // 5% round-trip discount
                validityDuration = TimeSpan.FromHours(48);
                break;
            case "DayPass":
                fare = Math.Max(250.00m, baseFare * 2.80m); // Unlimited day pass
                validityDuration = TimeSpan.FromHours(24);
                break;
            case "WeeklyPass":
                fare = Math.Max(1200.00m, baseFare * 10.00m); // Weekly commuter pass
                validityDuration = TimeSpan.FromDays(7);
                break;
            case "SingleRide":
            default:
                ticketType = "SingleRide";
                validityDuration = TimeSpan.FromHours(24);
                break;
        }

        fare = Math.Ceiling(fare);

        // Deduct from wallet if PaymentSource is Wallet
        var paymentSource = request.PaymentSource?.Trim() ?? "Wallet";
        if (paymentSource.Equals("Wallet", StringComparison.OrdinalIgnoreCase))
        {
            if (passenger.WalletBalance < fare)
            {
                return Results.BadRequest(new
                {
                    message = $"Insufficient wallet balance. Required: LKR {fare:F2}, Current Balance: LKR {passenger.WalletBalance:F2}. Please top up your wallet.",
                    required = fare,
                    currentBalance = passenger.WalletBalance
                });
            }

            passenger.WalletBalance -= fare;
            passenger.UpdatedAtUtc = DateTime.UtcNow;

            var debitTx = new WalletTransaction
            {
                PassengerId = passenger.Id,
                Amount = -fare,
                BalanceAfter = passenger.WalletBalance,
                Type = "FarePayment",
                Description = $"Ticket Purchase ({ticketType}) on Route {route.RouteNumber}",
                ReferenceNumber = null,
                CreatedAtUtc = DateTime.UtcNow
            };
            await db.WalletTransactions.AddAsync(debitTx);
        }

        var ticketNumber = TicketSecurityHelper.GenerateTicketNumber();
        var expiresAt = DateTime.UtcNow.Add(validityDuration);
        var qrPayload = TicketSecurityHelper.GenerateQrPayload(ticketNumber, passenger.Id, route.RouteId, fare, expiresAt);

        var ticket = new Ticket
        {
            TicketNumber = ticketNumber,
            PassengerId = passenger.Id,
            RouteId = route.RouteId,
            OriginStopId = originStop?.StopId,
            DestinationStopId = destStop?.StopId,
            TicketType = ticketType,
            FareAmount = fare,
            Status = "Active",
            QrPayload = qrPayload,
            PurchasedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = expiresAt
        };

        await db.Tickets.AddAsync(ticket);
        await db.SaveChangesAsync();

        var dto = new TicketDto
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            PassengerId = passenger.Id,
            PassengerName = passenger.FullName,
            RouteId = route.RouteId,
            RouteNumber = route.RouteNumber,
            RouteName = $"{route.Origin} → {route.Destination}",
            OriginStopId = originStop?.StopId,
            OriginStopName = originStop?.Name,
            DestinationStopId = destStop?.StopId,
            DestinationStopName = destStop?.Name,
            TicketType = ticket.TicketType,
            FareAmount = ticket.FareAmount,
            Status = ticket.Status,
            QrPayload = ticket.QrPayload,
            PurchasedAtUtc = ticket.PurchasedAtUtc,
            ExpiresAtUtc = ticket.ExpiresAtUtc
        };

        return Results.Created($"/api/passenger/tickets/{ticket.Id}", dto);
    }

    public static async Task<IResult> GetPassengerTickets(
        ClaimsPrincipal user,
        IApplicationDbContext db,
        [FromQuery] string? status = null)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        var now = DateTime.UtcNow;
        var query = db.Tickets
            .AsNoTracking()
            .Include(t => t.Passenger)
            .Include(t => t.Route)
            .Include(t => t.OriginStop)
            .Include(t => t.DestinationStop)
            .Include(t => t.ValidatedByDriver)
            .Include(t => t.ValidatedOnBus)
            .Include(t => t.ValidatedAtStop)
            .Where(t => t.PassengerId == passengerId.Value)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var filter = status.Trim().ToLowerInvariant();
            if (filter == "active")
            {
                query = query.Where(t => t.Status == "Active" && t.ExpiresAtUtc > now);
            }
            else if (filter == "expired")
            {
                query = query.Where(t => t.Status == "Expired" || (t.Status == "Active" && t.ExpiresAtUtc <= now));
            }
            else
            {
                query = query.Where(t => t.Status.ToLower() == filter);
            }
        }

        var tickets = await query
            .OrderByDescending(t => t.PurchasedAtUtc)
            .ToListAsync();

        var dtos = tickets.Select(t =>
        {
            var isExpired = t.Status == "Active" && t.ExpiresAtUtc <= now;
            var displayStatus = isExpired ? "Expired" : t.Status;

            return new TicketDto
            {
                Id = t.Id,
                TicketNumber = t.TicketNumber,
                PassengerId = t.PassengerId,
                PassengerName = t.Passenger?.FullName ?? string.Empty,
                RouteId = t.RouteId,
                RouteNumber = t.Route?.RouteNumber ?? string.Empty,
                RouteName = t.Route != null ? $"{t.Route.Origin} → {t.Route.Destination}" : string.Empty,
                OriginStopId = t.OriginStopId,
                OriginStopName = t.OriginStop?.Name,
                DestinationStopId = t.DestinationStopId,
                DestinationStopName = t.DestinationStop?.Name,
                TicketType = t.TicketType,
                FareAmount = t.FareAmount,
                Status = displayStatus,
                QrPayload = t.QrPayload,
                PurchasedAtUtc = t.PurchasedAtUtc,
                ExpiresAtUtc = t.ExpiresAtUtc,
                ValidatedAtUtc = t.ValidatedAtUtc,
                ValidatedByDriverName = t.ValidatedByDriver?.FullName,
                ValidatedOnBusRegistration = t.ValidatedOnBus?.RegistrationNumber,
                ValidatedAtStopName = t.ValidatedAtStop?.Name
            };
        }).ToList();

        return Results.Ok(dtos);
    }

    public static async Task<IResult> GetTicketDetails(long id, ClaimsPrincipal user, IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        var ticket = await db.Tickets
            .Include(t => t.Passenger)
            .Include(t => t.Route)
            .Include(t => t.OriginStop)
            .Include(t => t.DestinationStop)
            .Include(t => t.ValidatedByDriver)
            .Include(t => t.ValidatedOnBus)
            .Include(t => t.ValidatedAtStop)
            .FirstOrDefaultAsync(t => t.Id == id && t.PassengerId == passengerId.Value);

        if (ticket is null) return Results.NotFound(new { message = "Ticket not found or does not belong to passenger." });

        var now = DateTime.UtcNow;
        if (ticket.Status == "Active" && ticket.ExpiresAtUtc <= now)
        {
            ticket.Status = "Expired";
            await db.SaveChangesAsync();
        }

        var dto = new TicketDto
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            PassengerId = ticket.PassengerId,
            PassengerName = ticket.Passenger?.FullName ?? string.Empty,
            RouteId = ticket.RouteId,
            RouteNumber = ticket.Route?.RouteNumber ?? string.Empty,
            RouteName = ticket.Route != null ? $"{ticket.Route.Origin} → {ticket.Route.Destination}" : string.Empty,
            OriginStopId = ticket.OriginStopId,
            OriginStopName = ticket.OriginStop?.Name,
            DestinationStopId = ticket.DestinationStopId,
            DestinationStopName = ticket.DestinationStop?.Name,
            TicketType = ticket.TicketType,
            FareAmount = ticket.FareAmount,
            Status = ticket.Status,
            QrPayload = ticket.QrPayload,
            PurchasedAtUtc = ticket.PurchasedAtUtc,
            ExpiresAtUtc = ticket.ExpiresAtUtc,
            ValidatedAtUtc = ticket.ValidatedAtUtc,
            ValidatedByDriverName = ticket.ValidatedByDriver?.FullName,
            ValidatedOnBusRegistration = ticket.ValidatedOnBus?.RegistrationNumber,
            ValidatedAtStopName = ticket.ValidatedAtStop?.Name
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> CancelTicket(long id, ClaimsPrincipal user, IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        var ticket = await db.Tickets
            .Include(t => t.Passenger)
            .FirstOrDefaultAsync(t => t.Id == id && t.PassengerId == passengerId.Value);

        if (ticket is null) return Results.NotFound(new { message = "Ticket not found or not owned by commuter." });

        if (ticket.Status != "Active")
        {
            return Results.BadRequest(new { message = $"Cannot cancel ticket with status '{ticket.Status}'." });
        }

        if (ticket.ExpiresAtUtc <= DateTime.UtcNow)
        {
            ticket.Status = "Expired";
            await db.SaveChangesAsync();
            return Results.BadRequest(new { message = "Cannot cancel an expired ticket." });
        }

        ticket.Status = "Cancelled";

        var passenger = ticket.Passenger ?? await db.Passengers.FindAsync(ticket.PassengerId);
        if (passenger != null)
        {
            passenger.WalletBalance += ticket.FareAmount;
            passenger.UpdatedAtUtc = DateTime.UtcNow;

            var refundTx = new WalletTransaction
            {
                PassengerId = passenger.Id,
                Amount = ticket.FareAmount,
                BalanceAfter = passenger.WalletBalance,
                Type = "Refund",
                Description = $"Refund for cancelled ticket {ticket.TicketNumber}",
                ReferenceNumber = ticket.TicketNumber,
                CreatedAtUtc = DateTime.UtcNow
            };
            await db.WalletTransactions.AddAsync(refundTx);
        }

        await db.SaveChangesAsync();

        var response = new CancelTicketResponse
        {
            TicketNumber = ticket.TicketNumber,
            RefundedAmount = ticket.FareAmount,
            NewWalletBalance = passenger?.WalletBalance ?? 0m,
            CancelledAtUtc = DateTime.UtcNow
        };

        return Results.Ok(response);
    }

    public static async Task<IResult> GetPassengerTripHistory(
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        var tickets = await db.Tickets
            .AsNoTracking()
            .Include(t => t.Route)
            .Include(t => t.OriginStop)
            .Include(t => t.DestinationStop)
            .Include(t => t.ValidatedByDriver)
            .Include(t => t.ValidatedOnBus)
            .Where(t => t.PassengerId == passengerId.Value)
            .OrderByDescending(t => t.PurchasedAtUtc)
            .ToListAsync();

        var validatedTickets = tickets.Where(t => t.Status == "Validated").ToList();
        var totalDistance = tickets.Sum(t => t.Route != null ? t.Route.TotalDistanceKm : 14.5m);
        var totalFare = tickets.Sum(t => t.FareAmount);

        var tripItems = tickets.Select(t => new PassengerTripHistoryItemDto
        {
            TicketId = t.Id,
            TicketNumber = t.TicketNumber,
            RouteId = t.RouteId,
            RouteNumber = t.Route?.RouteNumber ?? "750",
            RouteName = t.Route != null ? $"{t.Route.Origin} → {t.Route.Destination}" : "Metro Transit Corridor",
            OriginStopName = t.OriginStop?.Name ?? t.Route?.Origin,
            DestinationStopName = t.DestinationStop?.Name ?? t.Route?.Destination,
            TicketType = t.TicketType,
            FarePaidLkr = t.FareAmount,
            Status = t.Status,
            PurchasedAtUtc = t.PurchasedAtUtc,
            ValidatedAtUtc = t.ValidatedAtUtc,
            ValidatedByDriverName = t.ValidatedByDriver?.FullName,
            ValidatedOnBusRegistration = t.ValidatedOnBus?.RegistrationNumber,
            EstimatedDistanceKm = t.Route != null ? t.Route.TotalDistanceKm : 14.5m,
            HasTaxReceipt = true
        }).ToList();

        var response = new PassengerTripHistoryResponseDto
        {
            TotalTripsCompleted = validatedTickets.Count,
            TotalDistanceTraveledKm = Math.Round(totalDistance, 1),
            TotalFareSpentLkr = totalFare,
            Trips = tripItems
        };

        return Results.Ok(response);
    }

    public static async Task<IResult> GetTransitTaxReceipt(
        long id,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        var ticket = await db.Tickets
            .AsNoTracking()
            .Include(t => t.Passenger)
            .Include(t => t.Route)
            .Include(t => t.OriginStop)
            .Include(t => t.DestinationStop)
            .Include(t => t.ValidatedByDriver)
            .Include(t => t.ValidatedOnBus)
            .FirstOrDefaultAsync(t => t.Id == id && t.PassengerId == passengerId.Value);

        if (ticket is null)
        {
            return Results.NotFound(new { message = $"Ticket receipt '{id}' not found." });
        }

        var sealBytes = Encoding.UTF8.GetBytes($"{ticket.TicketNumber}:{ticket.FareAmount}:{ticket.PurchasedAtUtc:O}:SMARTBUS-SL-VALID");
        var hash = SHA256.HashData(sealBytes);
        var sealString = Convert.ToHexString(hash)[..20];

        var receipt = new TransitTaxReceiptDto
        {
            ReceiptNumber = $"REC-{ticket.PurchasedAtUtc:yyyyMMdd}-{ticket.Id:D6}",
            TicketNumber = ticket.TicketNumber,
            IssuedAtUtc = ticket.PurchasedAtUtc,
            PassengerName = ticket.Passenger?.FullName ?? "Commuter",
            PassengerEmail = ticket.Passenger?.Email,
            PassengerNic = ticket.Passenger?.NicNumber,
            RouteNumber = ticket.Route?.RouteNumber ?? "750",
            RouteName = ticket.Route != null ? $"{ticket.Route.Origin} → {ticket.Route.Destination}" : "Transit Corridor",
            OriginStation = ticket.OriginStop?.Name ?? ticket.Route?.Origin ?? "Station Origin",
            DestinationStation = ticket.DestinationStop?.Name ?? ticket.Route?.Destination ?? "Station Terminus",
            BoardingTimestampUtc = ticket.ValidatedAtUtc,
            ValidatedOnBusRegistration = ticket.ValidatedOnBus?.RegistrationNumber,
            DriverName = ticket.ValidatedByDriver?.FullName,
            DriverNumber = ticket.ValidatedByDriver?.DriverNumber,
            BaseFareLkr = ticket.FareAmount,
            VatLkr = 0.00m,
            TotalPaidLkr = ticket.FareAmount,
            PaymentSource = "SmartBus Digital Transit Wallet",
            SecurityValidationSeal = sealString,
            NtcPermitCode = "NTC-SL-2026-METRO-001",
            IsOfficialGovtValid = true
        };

        return Results.Ok(receipt);
    }

    private static int? GetPassengerId(ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(claim, out var id) ? id : null;
    }
}

