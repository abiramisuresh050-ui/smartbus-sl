using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.PassengerTransit;
using SmartBus.Application.Features.Ticketing;
using SmartBus.Application.Features.Ticketing.DTOs;
using SmartBus.Domain.Entities;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.API.Endpoints;

public static class DriverValidatorEndpoints
{
    public static IEndpointRouteBuilder MapDriverValidatorEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/driver/validator")
            .RequireAuthorization("RequireDriverRole")
            .WithTags("Driver Contactless QR Validator");

        // Scan and validate QR ticket or commuter contactless pass
        group.MapPost("/scan", ValidateQrScan)
            .WithName("ValidateTicketScan")
            .WithSummary("Validate passenger digital QR ticket or contactless tap-and-go commuter pass with automatic fare deduction");

        // Shift scan audit history and revenue summary
        group.MapGet("/history", GetValidatorShiftHistory)
            .WithName("GetValidatorShiftHistory")
            .WithSummary("Retrieve today's ticket scan audit trail, revenue validated, and live passenger boarding count");

        return app;
    }

    public static async Task<IResult> ValidateQrScan(
        ClaimsPrincipal user,
        ValidateQrScanRequest request,
        IApplicationDbContext db)
    {
        var driverId = GetDriverId(user);
        if (!driverId.HasValue) return Results.Unauthorized();

        var driver = await db.Drivers
            .Include(d => d.AssignedBus)
            .FirstOrDefaultAsync(d => d.Id == driverId.Value);

        if (driver is null) return Results.NotFound(new { message = "Driver profile not found." });

        if (string.IsNullOrWhiteSpace(request.QrPayload))
        {
            return Results.BadRequest(new { message = "QR payload is required for scanning." });
        }

        // Determine active bus
        var busId = !string.IsNullOrWhiteSpace(request.BusId)
            ? request.BusId.Trim()
            : driver.AssignedBusId;

        // Find active schedule for the driver or bus
        var activeSchedule = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Route)
            .FirstOrDefaultAsync(s =>
                s.Status == "Active" &&
                (s.DriverId == driver.Id || (busId != null && s.BusId == busId)));

        if (string.IsNullOrEmpty(busId) && activeSchedule != null)
        {
            busId = activeSchedule.BusId;
        }

        var bus = !string.IsNullOrEmpty(busId)
            ? await db.Buses.FirstOrDefaultAsync(b => b.BusId == busId)
            : null;

        var (scanType, identifier, passengerId) = TicketSecurityHelper.ParseQrScan(request.QrPayload);
        var now = DateTime.UtcNow;

        // Signed codes must carry a valid signature. A commuter pass is only an id, so it is accepted only when signed:
        // without this check anyone could charge any passenger's wallet by guessing their id.
        var signature = TicketSecurityHelper.VerifyQr(request.QrPayload);
        if (signature == QrSignatureStatus.Invalid || (scanType == "PASS" && signature != QrSignatureStatus.Valid))
        {
            return Results.Ok(new TicketValidationResultDto
            {
                IsValid = false,
                Code = "INVALID_QR",
                Message = signature == QrSignatureStatus.Invalid
                    ? "QR signature check failed: this code was altered or was not issued by SmartBus SL."
                    : "This pass code is not signed. Ask the commuter to open their pass in the SmartBus SL app."
            });
        }

        // =====================================================================
        // CASE A: PRE-PURCHASED DIGITAL TICKET (TKT-...)
        // =====================================================================
        if (scanType == "TICKET")
        {
            var ticket = await db.Tickets
                .Include(t => t.Passenger)
                .Include(t => t.Route)
                .Include(t => t.ValidatedByDriver)
                .Include(t => t.ValidatedOnBus)
                .FirstOrDefaultAsync(t =>
                    t.TicketNumber == identifier ||
                    t.QrPayload == request.QrPayload.Trim());

            if (ticket is null)
            {
                return Results.Ok(new TicketValidationResultDto
                {
                    IsValid = false,
                    Code = "INVALID_QR",
                    Message = "Ticket not recognized in SmartBus SL system."
                });
            }

            if (ticket.Status == "Validated")
            {
                var valTime = ticket.ValidatedAtUtc?.ToString("HH:mm:ss") ?? "earlier";
                return Results.Ok(new TicketValidationResultDto
                {
                    IsValid = false,
                    Code = "ALREADY_USED",
                    Message = $"Ticket already validated at {valTime} on Bus {ticket.ValidatedOnBus?.RegistrationNumber ?? ticket.ValidatedOnBusId ?? "fleet unit"}.",
                    TicketNumber = ticket.TicketNumber,
                    PassengerName = ticket.Passenger?.FullName,
                    TicketType = ticket.TicketType,
                    RouteNumber = ticket.Route?.RouteNumber,
                    ValidatedAtUtc = ticket.ValidatedAtUtc
                });
            }

            if (ticket.Status == "Cancelled")
            {
                return Results.Ok(new TicketValidationResultDto
                {
                    IsValid = false,
                    Code = "CANCELLED",
                    Message = "Ticket has been cancelled and refunded to commuter wallet.",
                    TicketNumber = ticket.TicketNumber,
                    PassengerName = ticket.Passenger?.FullName
                });
            }

            if (ticket.ExpiresAtUtc <= now || ticket.Status == "Expired")
            {
                ticket.Status = "Expired";
                await db.SaveChangesAsync();
                return Results.Ok(new TicketValidationResultDto
                {
                    IsValid = false,
                    Code = "EXPIRED",
                    Message = $"Ticket expired on {ticket.ExpiresAtUtc:yyyy-MM-dd HH:mm}.",
                    TicketNumber = ticket.TicketNumber,
                    PassengerName = ticket.Passenger?.FullName
                });
            }

            // Check Route compatibility
            if (activeSchedule?.RouteId != null && ticket.RouteId != activeSchedule.RouteId)
            {
                return Results.Ok(new TicketValidationResultDto
                {
                    IsValid = false,
                    Code = "ROUTE_MISMATCH",
                    Message = $"Ticket is valid for Route {ticket.Route?.RouteNumber ?? ticket.RouteId}, but this vehicle is operating on Route {activeSchedule.Route?.RouteNumber ?? activeSchedule.RouteId}.",
                    TicketNumber = ticket.TicketNumber,
                    PassengerName = ticket.Passenger?.FullName,
                    RouteNumber = ticket.Route?.RouteNumber
                });
            }

            // Mark ticket as Validated
            ticket.Status = "Validated";
            ticket.ValidatedAtUtc = now;
            ticket.ValidatedByDriverId = driver.Id;
            ticket.ValidatedOnBusId = busId;
            ticket.ValidatedAtStopId = request.StopId;

            // Increment bus passenger count via OccupancyLog
            var newOccupancy = await RecordBoardingOccupancy(busId, db, bus?.Capacity ?? 54);
            await db.SaveChangesAsync();

            return Results.Ok(new TicketValidationResultDto
            {
                IsValid = true,
                Code = "VALID_TICKET",
                Message = "Ticket verified successfully. Welcome aboard!",
                TicketNumber = ticket.TicketNumber,
                PassengerName = ticket.Passenger?.FullName,
                TicketType = ticket.TicketType,
                FareDeducted = ticket.FareAmount,
                RouteNumber = ticket.Route?.RouteNumber,
                RouteName = ticket.Route != null ? $"{ticket.Route.Origin} → {ticket.Route.Destination}" : string.Empty,
                ValidatedAtUtc = ticket.ValidatedAtUtc,
                PassengerCountNow = newOccupancy
            });
        }

        // =====================================================================
        // CASE B: CONTACTLESS COMMUTER PASS / TAP-TO-PAY (PASS-...)
        // =====================================================================
        if (scanType == "PASS" && passengerId.HasValue)
        {
            var passenger = await db.Passengers.FirstOrDefaultAsync(p => p.Id == passengerId.Value);
            if (passenger is null)
            {
                return Results.Ok(new TicketValidationResultDto
                {
                    IsValid = false,
                    Code = "INVALID_QR",
                    Message = "Commuter pass account not found."
                });
            }

            if (!passenger.IsActive)
            {
                return Results.Ok(new TicketValidationResultDto
                {
                    IsValid = false,
                    Code = "ACCOUNT_INACTIVE",
                    Message = "Passenger transit account is deactivated."
                });
            }

            // Calculate fare for active route or default standard fare
            var route = activeSchedule?.Route ?? (bus?.CurrentRouteId != null
                ? await db.Routes.FirstOrDefaultAsync(r => r.RouteId == bus.CurrentRouteId)
                : null);

            var tripDistance = route?.TotalDistanceKm ?? 10.00m;
            var fare = PassengerTransitHelpers.CalculateEstimatedFareLkr(tripDistance, bus?.Model);

            if (passenger.WalletBalance < fare)
            {
                return Results.Ok(new TicketValidationResultDto
                {
                    IsValid = false,
                    Code = "INSUFFICIENT_FUNDS",
                    Message = $"Insufficient balance (LKR {passenger.WalletBalance:F2}). Route fare is LKR {fare:F2}. Commuter must top up.",
                    PassengerName = passenger.FullName,
                    RemainingBalance = passenger.WalletBalance,
                    FareDeducted = fare
                });
            }

            // Deduct fare
            passenger.WalletBalance -= fare;
            passenger.UpdatedAtUtc = now;

            var ticketNumber = TicketSecurityHelper.GenerateTicketNumber();

            var debitTx = new WalletTransaction
            {
                PassengerId = passenger.Id,
                Amount = -fare,
                BalanceAfter = passenger.WalletBalance,
                Type = "FarePayment",
                Description = $"Contactless Tap-to-Pay on Route {route?.RouteNumber ?? "Transit"}",
                ReferenceNumber = ticketNumber,
                CreatedAtUtc = now
            };
            await db.WalletTransactions.AddAsync(debitTx);

            // Create pre-validated ticket record
            var ticket = new Ticket
            {
                TicketNumber = ticketNumber,
                PassengerId = passenger.Id,
                RouteId = route?.RouteId ?? "ROUTE-750",
                TicketType = "SingleRide",
                FareAmount = fare,
                Status = "Validated",
                QrPayload = request.QrPayload,
                PurchasedAtUtc = now,
                ExpiresAtUtc = now.AddHours(24),
                ValidatedAtUtc = now,
                ValidatedByDriverId = driver.Id,
                ValidatedOnBusId = busId,
                ValidatedAtStopId = request.StopId
            };
            await db.Tickets.AddAsync(ticket);

            // Increment bus passenger count via OccupancyLog
            var newOccupancy = await RecordBoardingOccupancy(busId, db, bus?.Capacity ?? 54);
            await db.SaveChangesAsync();

            return Results.Ok(new TicketValidationResultDto
            {
                IsValid = true,
                Code = "WALLET_DEBITED",
                Message = $"Tap accepted! LKR {fare:F2} debited. Balance: LKR {passenger.WalletBalance:F2}.",
                TicketNumber = ticket.TicketNumber,
                PassengerName = passenger.FullName,
                TicketType = "Contactless Tap",
                FareDeducted = fare,
                RemainingBalance = passenger.WalletBalance,
                RouteNumber = route?.RouteNumber,
                RouteName = route != null ? $"{route.Origin} → {route.Destination}" : string.Empty,
                ValidatedAtUtc = now,
                PassengerCountNow = newOccupancy
            });
        }

        return Results.Ok(new TicketValidationResultDto
        {
            IsValid = false,
            Code = "INVALID_QR",
            Message = "Unrecognized QR code or transit barcode payload."
        });
    }

    public static async Task<IResult> GetValidatorShiftHistory(ClaimsPrincipal user, IApplicationDbContext db)
    {
        var driverId = GetDriverId(user);
        if (!driverId.HasValue) return Results.Unauthorized();

        var driver = await db.Drivers
            .AsNoTracking()
            .Include(d => d.AssignedBus)
            .FirstOrDefaultAsync(d => d.Id == driverId.Value);

        if (driver is null) return Results.NotFound(new { message = "Driver profile not found." });

        var todayUtc = DateTime.UtcNow.Date;

        var validatedTicketsToday = await db.Tickets
            .AsNoTracking()
            .Include(t => t.Passenger)
            .Include(t => t.Route)
            .Where(t =>
                t.ValidatedByDriverId == driver.Id &&
                t.Status == "Validated" &&
                t.ValidatedAtUtc >= todayUtc)
            .OrderByDescending(t => t.ValidatedAtUtc)
            .ToListAsync();

        var totalFare = validatedTicketsToday.Sum(t => t.FareAmount);
        var totalScans = validatedTicketsToday.Count;

        var recentScans = validatedTicketsToday.Take(30).Select(t => new ValidatorScanHistoryItemDto
        {
            Id = t.Id,
            TicketNumber = t.TicketNumber,
            PassengerName = t.Passenger?.FullName ?? "Commuter",
            TicketType = t.TicketType,
            FareAmount = t.FareAmount,
            RouteNumber = t.Route?.RouteNumber ?? string.Empty,
            Status = t.Status,
            ValidatedAtUtc = t.ValidatedAtUtc ?? t.PurchasedAtUtc,
            ScanType = t.TicketType == "Contactless Tap" ? "TapPay" : "Ticket"
        }).ToList();

        // Get latest occupancy for driver's bus
        var busId = driver.AssignedBusId;
        int currentOccupancy = 0;
        if (!string.IsNullOrEmpty(busId))
        {
            var latestOcc = await db.OccupancyLogs
                .AsNoTracking()
                .Where(o => o.BusId == busId)
                .OrderByDescending(o => o.RecordedAtUtc)
                .FirstOrDefaultAsync();

            currentOccupancy = latestOcc?.CurrentOccupancy ?? 0;
        }

        var summary = new ValidatorShiftSummaryDto
        {
            DriverId = driver.Id,
            DriverName = driver.FullName,
            BusId = driver.AssignedBusId,
            BusRegistration = driver.AssignedBus?.RegistrationNumber,
            TotalScansToday = totalScans,
            ValidTicketsCount = totalScans,
            TotalFareCollected = totalFare,
            CurrentOccupancy = currentOccupancy,
            RecentScans = recentScans
        };

        return Results.Ok(summary);
    }

    private static async Task<int> RecordBoardingOccupancy(string? busId, IApplicationDbContext db, int capacity)
    {
        if (string.IsNullOrEmpty(busId)) return 1;

        var latestOcc = await db.OccupancyLogs
            .Where(o => o.BusId == busId)
            .OrderByDescending(o => o.RecordedAtUtc)
            .FirstOrDefaultAsync();

        var prevOccupancy = latestOcc?.CurrentOccupancy ?? 0;
        var newOccupancy = Math.Min(capacity, prevOccupancy + 1);
        // Percentage of seating capacity, the same unit as every other occupancy source
        var occupancyRate = capacity > 0 ? Math.Round((decimal)newOccupancy / capacity * 100m, 1) : 0m;

        var crowdLevel = CrowdLevels.Classify(occupancyRate, latestOcc?.CrowdLevel);

        var occLog = new OccupancyLog
        {
            BusId = busId,
            InCount = 1,
            OutCount = 0,
            CurrentOccupancy = newOccupancy,
            OccupancyRate = occupancyRate,
            CrowdLevel = crowdLevel,
            RecordedAtUtc = DateTime.UtcNow
        };

        await db.OccupancyLogs.AddAsync(occLog);
        return newOccupancy;
    }

    private static int? GetDriverId(ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(claim, out var id) ? id : null;
    }
}

