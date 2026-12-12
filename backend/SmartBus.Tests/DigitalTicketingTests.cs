using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Ticketing;
using SmartBus.Application.Features.Ticketing.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class DigitalTicketingTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // 1. Seed Passengers
        var passenger1 = new Passenger
        {
            Id = 1,
            FullName = "Nuwan Gunasekara",
            Email = "nuwan@commuter.lk",
            PhoneNumber = "0771234567",
            WalletBalance = 500.00m,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var passengerPoor = new Passenger
        {
            Id = 2,
            FullName = "Kamal LowBalance",
            Email = "kamal@commuter.lk",
            PhoneNumber = "0779998877",
            WalletBalance = 10.00m, // Only 10 LKR
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Passengers.AddRange(passenger1, passengerPoor);

        // 2. Seed Route 100
        var route100 = new Route
        {
            RouteId = "ROUTE-100",
            RouteNumber = "100",
            Origin = "Panadura",
            Destination = "Colombo Fort",
            TotalDistanceKm = 28.5m,
            EstimatedDurationMin = 75,
            CreatedAtUtc = DateTime.UtcNow
        };

        route100.Stops.Add(new Stop
        {
            StopId = "STOP-100-01",
            RouteId = "ROUTE-100",
            Name = "Panadura Stand",
            Latitude = 6.7132m,
            Longitude = 79.9074m,
            SequenceOrder = 1
        });

        route100.Stops.Add(new Stop
        {
            StopId = "STOP-100-02",
            RouteId = "ROUTE-100",
            Name = "Moratuwa Junction",
            Latitude = 6.7735m,
            Longitude = 79.8826m,
            SequenceOrder = 2
        });

        route100.Stops.Add(new Stop
        {
            StopId = "STOP-100-03",
            RouteId = "ROUTE-100",
            Name = "Colombo Fort Terminal",
            Latitude = 6.9344m,
            Longitude = 79.8512m,
            SequenceOrder = 3
        });

        // Seed Route 138
        var route138 = new Route
        {
            RouteId = "ROUTE-138",
            RouteNumber = "138",
            Origin = "Homagama",
            Destination = "Pettah",
            TotalDistanceKm = 24.0m,
            EstimatedDurationMin = 60,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Routes.AddRange(route100, route138);

        // 3. Seed Bus
        var bus1 = new Bus
        {
            BusId = "BUS-100-01",
            RegistrationNumber = "WP-ND-4521",
            Capacity = 54,
            CurrentRouteId = "ROUTE-100",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Buses.Add(bus1);

        // 4. Seed Driver
        var driver = new Driver
        {
            Id = 1,
            DriverNumber = "DRV-100-01",
            FullName = "Sunil Perera",
            NicNumber = "198012345678",
            LicenseNumber = "B-1234567",
            ContactNumber = "0771122334",
            IsActive = true,
            AssignedBusId = "BUS-100-01",
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Drivers.Add(driver);

        // 5. Seed Active Schedule
        var activeSchedule = new Schedule
        {
            Id = 1,
            RouteId = "ROUTE-100",
            BusId = "BUS-100-01",
            DriverId = 1,
            DepartureTime = new TimeSpan(7, 30, 0),
            ArrivalTime = new TimeSpan(8, 45, 0),
            Status = "Active",
            CurrentStopSequence = 1,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Schedules.Add(activeSchedule);

        // 6. Seed Occupancy Log
        context.OccupancyLogs.Add(new OccupancyLog
        {
            LogId = 1,
            BusId = "BUS-100-01",
            InCount = 5,
            OutCount = 0,
            CurrentOccupancy = 5,
            OccupancyRate = 9.3m,
            CrowdLevel = "Low",
            RecordedAtUtc = DateTime.UtcNow
        });

        context.SaveChanges();
        return context;
    }

    private ClaimsPrincipal CreatePassengerClaims(int passengerId = 1)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, passengerId.ToString()),
            new Claim(ClaimTypes.Role, "Passenger")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    private ClaimsPrincipal CreateDriverClaims(int driverId = 1)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, driverId.ToString()),
            new Claim(ClaimTypes.Role, "Driver")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    [Fact]
    public async Task GetWalletSummary_ReturnsAccurateBalanceAndTransactions()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var result = await PassengerTicketEndpoints.GetWalletSummary(principal, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<WalletSummaryDto>>(result);
        Assert.Equal(500.00m, typed.Value!.WalletBalance);
        Assert.Equal("Nuwan Gunasekara", typed.Value.PassengerName);
    }

    [Fact]
    public async Task TopUpWallet_ValidAmount_CreditsBalanceAndRecordsTransaction()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var request = new TopUpWalletRequest
        {
            Amount = 1000.00m,
            PaymentMethod = "MasterCard",
            PaymentReference = "PAY-TX-998877"
        };

        var result = await PassengerTicketEndpoints.TopUpWallet(principal, request, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var passenger = await db.Passengers.FindAsync(1);
        Assert.Equal(1500.00m, passenger!.WalletBalance);

        var tx = await db.WalletTransactions.FirstOrDefaultAsync(t => t.ReferenceNumber == "PAY-TX-998877");
        Assert.NotNull(tx);
        Assert.Equal(1000.00m, tx.Amount);
        Assert.Equal(1500.00m, tx.BalanceAfter);
        Assert.Equal("TopUp", tx.Type);
    }

    [Fact]
    public async Task TopUpWallet_InvalidAmount_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var request = new TopUpWalletRequest { Amount = 10.00m }; // Minimum is 50.00

        var result = await PassengerTicketEndpoints.TopUpWallet(principal, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task PurchaseTicket_ValidWalletPayment_DeductsBalanceGeneratesQrAndCreatesTicket()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var request = new PurchaseTicketRequest
        {
            RouteId = "ROUTE-100",
            OriginStopId = "STOP-100-01",
            DestinationStopId = "STOP-100-03",
            TicketType = "SingleRide",
            PaymentSource = "Wallet"
        };

        var result = await PassengerTicketEndpoints.PurchaseTicket(principal, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        var created = Assert.IsType<Created<TicketDto>>(result);
        Assert.StartsWith("TKT-", created.Value!.TicketNumber);
        Assert.Equal("Active", created.Value.Status);
        Assert.NotEmpty(created.Value.QrPayload);
        Assert.True(created.Value.FareAmount > 30m);

        // Verify wallet was debited
        var passenger = await db.Passengers.FindAsync(1);
        Assert.Equal(500.00m - created.Value.FareAmount, passenger!.WalletBalance);
    }

    [Fact]
    public async Task PurchaseTicket_InsufficientBalance_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(2); // Passenger 2 only has 10.00 LKR

        var request = new PurchaseTicketRequest
        {
            RouteId = "ROUTE-100",
            OriginStopId = "STOP-100-01",
            DestinationStopId = "STOP-100-03",
            TicketType = "SingleRide",
            PaymentSource = "Wallet"
        };

        var result = await PassengerTicketEndpoints.PurchaseTicket(principal, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
    }

    [Fact]
    public async Task PurchaseTicket_InvalidRoute_ReturnsNotFound()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var request = new PurchaseTicketRequest
        {
            RouteId = "ROUTE-GHOST",
            PaymentSource = "Wallet"
        };

        var result = await PassengerTicketEndpoints.PurchaseTicket(principal, request, db);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
    }

    [Fact]
    public async Task GetPassengerTickets_ReturnsCommuterTicketsFiltered()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        // Buy 1 ticket
        await PassengerTicketEndpoints.PurchaseTicket(principal, new PurchaseTicketRequest
        {
            RouteId = "ROUTE-100",
            TicketType = "SingleRide"
        }, db);

        var result = await PassengerTicketEndpoints.GetPassengerTickets(principal, db, status: "Active");

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<List<TicketDto>>>(result);
        Assert.Single(typed.Value!);
        Assert.Equal("Active", typed.Value![0].Status);
    }

    [Fact]
    public async Task GetTicketDetails_ValidTicket_ReturnsTicketReceipt()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var created = await PassengerTicketEndpoints.PurchaseTicket(principal, new PurchaseTicketRequest
        {
            RouteId = "ROUTE-100",
            TicketType = "SingleRide"
        }, db);

        var ticketId = Assert.IsType<Created<TicketDto>>(created).Value!.Id;

        var result = await PassengerTicketEndpoints.GetTicketDetails(ticketId, principal, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<TicketDto>>(result);
        Assert.Equal(ticketId, typed.Value!.Id);
    }

    [Fact]
    public async Task CancelTicket_ActiveTicket_CancelsAndRefundsWallet()
    {
        using var db = CreateDbContext();
        var principal = CreatePassengerClaims(1);

        var created = await PassengerTicketEndpoints.PurchaseTicket(principal, new PurchaseTicketRequest
        {
            RouteId = "ROUTE-100",
            TicketType = "SingleRide"
        }, db);

        var ticketDto = Assert.IsType<Created<TicketDto>>(created).Value!;

        var cancelResult = await PassengerTicketEndpoints.CancelTicket(ticketDto.Id, principal, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(cancelResult);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        // Wallet balance refunded back to 500.00
        var passenger = await db.Passengers.FindAsync(1);
        Assert.Equal(500.00m, passenger!.WalletBalance);

        // Ticket status is Cancelled
        var ticket = await db.Tickets.FindAsync(ticketDto.Id);
        Assert.Equal("Cancelled", ticket!.Status);
    }

    [Fact]
    public async Task ValidateQrScan_ValidPrePurchasedTicket_ValidatesSuccessfullyAndIncrementsOccupancy()
    {
        using var db = CreateDbContext();
        var passengerPrincipal = CreatePassengerClaims(1);
        var driverPrincipal = CreateDriverClaims(1);

        // 1. Commuter buys ticket
        var created = await PassengerTicketEndpoints.PurchaseTicket(passengerPrincipal, new PurchaseTicketRequest
        {
            RouteId = "ROUTE-100",
            OriginStopId = "STOP-100-01",
            DestinationStopId = "STOP-100-03",
            TicketType = "SingleRide"
        }, db);

        var ticketDto = Assert.IsType<Created<TicketDto>>(created).Value!;

        // 2. Driver scans QR code at station
        var scanRequest = new ValidateQrScanRequest
        {
            QrPayload = ticketDto.QrPayload,
            BusId = "BUS-100-01",
            StopId = "STOP-100-01"
        };

        var scanResult = await DriverValidatorEndpoints.ValidateQrScan(driverPrincipal, scanRequest, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(scanResult);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(scanResult);
        Assert.True(typed.Value!.IsValid);
        Assert.Equal("VALID_TICKET", typed.Value.Code);
        Assert.Equal("Nuwan Gunasekara", typed.Value.PassengerName);
        Assert.Equal(6, typed.Value.PassengerCountNow); // 5 + 1 = 6

        // Ticket marked Validated in DB
        var ticketInDb = await db.Tickets.FindAsync(ticketDto.Id);
        Assert.Equal("Validated", ticketInDb!.Status);
        Assert.NotNull(ticketInDb.ValidatedAtUtc);

        // The scan must store the rate as a percentage, like every other source
        var log = db.OccupancyLogs.OrderByDescending(o => o.LogId).First();
        var capacity = db.Buses.Single(x => x.BusId == "BUS-100-01").Capacity;
        Assert.Equal(Math.Round(6m / capacity * 100m, 1), log.OccupancyRate);
    }

    [Fact]
    public async Task ValidateQrScan_AlreadyValidatedTicket_ReturnsAlreadyUsedCode()
    {
        using var db = CreateDbContext();
        var passengerPrincipal = CreatePassengerClaims(1);
        var driverPrincipal = CreateDriverClaims(1);

        var created = await PassengerTicketEndpoints.PurchaseTicket(passengerPrincipal, new PurchaseTicketRequest
        {
            RouteId = "ROUTE-100",
            TicketType = "SingleRide"
        }, db);

        var ticketDto = Assert.IsType<Created<TicketDto>>(created).Value!;

        var scanRequest = new ValidateQrScanRequest { QrPayload = ticketDto.QrPayload };

        // First scan succeeds
        await DriverValidatorEndpoints.ValidateQrScan(driverPrincipal, scanRequest, db);

        // Second scan fails with ALREADY_USED
        var secondScanResult = await DriverValidatorEndpoints.ValidateQrScan(driverPrincipal, scanRequest, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(secondScanResult);
        Assert.False(typed.Value!.IsValid);
        Assert.Equal("ALREADY_USED", typed.Value.Code);
    }

    [Fact]
    public async Task ValidateQrScan_ExpiredTicket_ReturnsExpiredCode()
    {
        using var db = CreateDbContext();
        var driverPrincipal = CreateDriverClaims(1);

        // Seed expired ticket
        var expiredTicket = new Ticket
        {
            TicketNumber = "TKT-EXPIRED-99",
            PassengerId = 1,
            RouteId = "ROUTE-100",
            FareAmount = 50.00m,
            Status = "Active",
            QrPayload = "TKT-EXPIRED-99",
            PurchasedAtUtc = DateTime.UtcNow.AddDays(-3),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(-2) // Expired 2 days ago
        };
        db.Tickets.Add(expiredTicket);
        await db.SaveChangesAsync();

        var scanRequest = new ValidateQrScanRequest { QrPayload = "TKT-EXPIRED-99" };
        var result = await DriverValidatorEndpoints.ValidateQrScan(driverPrincipal, scanRequest, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.False(typed.Value!.IsValid);
        Assert.Equal("EXPIRED", typed.Value.Code);
    }

    [Fact]
    public async Task ValidateQrScan_RouteMismatch_ReturnsRouteMismatchCode()
    {
        using var db = CreateDbContext();
        var driverPrincipal = CreateDriverClaims(1);

        // Ticket is for Route 138, but driver bus is on Route 100
        var ticket138 = new Ticket
        {
            TicketNumber = "TKT-ROUTE-138-01",
            PassengerId = 1,
            RouteId = "ROUTE-138",
            FareAmount = 80.00m,
            Status = "Active",
            QrPayload = "TKT-ROUTE-138-01",
            PurchasedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
        };
        db.Tickets.Add(ticket138);
        await db.SaveChangesAsync();

        var scanRequest = new ValidateQrScanRequest { QrPayload = "TKT-ROUTE-138-01" };
        var result = await DriverValidatorEndpoints.ValidateQrScan(driverPrincipal, scanRequest, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.False(typed.Value!.IsValid);
        Assert.Equal("ROUTE_MISMATCH", typed.Value.Code);
    }

    [Fact]
    public async Task ValidateQrScan_ContactlessCommuterPass_DebitsWalletAndCreatesValidatedTicket()
    {
        using var db = CreateDbContext();
        var driverPrincipal = CreateDriverClaims(1);

        // Passenger 1 has 500 LKR wallet balance
        // Generates commuter pass QR: SMARTBUS:PASS:1:XXXX
        var passQr = TicketSecurityHelper.GenerateCommuterPassQr(1);

        var scanRequest = new ValidateQrScanRequest
        {
            QrPayload = passQr,
            BusId = "BUS-100-01"
        };

        var result = await DriverValidatorEndpoints.ValidateQrScan(driverPrincipal, scanRequest, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.True(typed.Value!.IsValid);
        Assert.Equal("WALLET_DEBITED", typed.Value.Code);
        Assert.NotNull(typed.Value.FareDeducted);
        Assert.True(typed.Value.RemainingBalance < 500.00m);

        // Wallet was debited in DB
        var passenger = await db.Passengers.FindAsync(1);
        Assert.Equal(typed.Value.RemainingBalance, passenger!.WalletBalance);

        // Verified ticket created in DB
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.TicketNumber == typed.Value.TicketNumber);
        Assert.NotNull(ticket);
        Assert.Equal("Validated", ticket.Status);
    }

    [Fact]
    public async Task ValidateQrScan_ContactlessPass_InsufficientFunds_ReturnsInsufficientFundsCode()
    {
        using var db = CreateDbContext();
        var driverPrincipal = CreateDriverClaims(1);

        // Passenger 2 has only 10.00 LKR
        var passQr = TicketSecurityHelper.GenerateCommuterPassQr(2);

        var scanRequest = new ValidateQrScanRequest { QrPayload = passQr };
        var result = await DriverValidatorEndpoints.ValidateQrScan(driverPrincipal, scanRequest, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.False(typed.Value!.IsValid);
        Assert.Equal("INSUFFICIENT_FUNDS", typed.Value.Code);
    }

    [Fact]
    public async Task ValidateQrScan_InvalidQrString_ReturnsInvalidQrCode()
    {
        using var db = CreateDbContext();
        var driverPrincipal = CreateDriverClaims(1);

        var scanRequest = new ValidateQrScanRequest { QrPayload = "RANDOM-GARBAGE-STRING" };
        var result = await DriverValidatorEndpoints.ValidateQrScan(driverPrincipal, scanRequest, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.False(typed.Value!.IsValid);
        Assert.Equal("INVALID_QR", typed.Value.Code);
    }

    // ---- QR signature verification ----

    private static string Tamper(string payload)
    {
        // Replace the final signature segment with a value that cannot match
        var i = payload.LastIndexOf(':');
        return payload[..(i + 1)] + new string('0', payload.Length - i - 1);
    }

    [Fact]
    public async Task ValidateQrScan_TicketWithAlteredSignature_IsRejectedAndNotUsed()
    {
        using var db = CreateDbContext();
        var created = await PassengerTicketEndpoints.PurchaseTicket(CreatePassengerClaims(1),
            new PurchaseTicketRequest { RouteId = "ROUTE-100", TicketType = "SingleRide" }, db);
        var ticketDto = Assert.IsType<Created<TicketDto>>(created).Value!;

        var result = await DriverValidatorEndpoints.ValidateQrScan(CreateDriverClaims(1),
            new ValidateQrScanRequest { QrPayload = Tamper(ticketDto.QrPayload), BusId = "BUS-100-01" }, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.False(typed.Value!.IsValid);
        Assert.Equal("INVALID_QR", typed.Value.Code);
        Assert.NotEqual("Validated", (await db.Tickets.FindAsync(ticketDto.Id))!.Status);
    }

    [Fact]
    public async Task ValidateQrScan_TicketWithAlteredFare_IsRejected()
    {
        using var db = CreateDbContext();
        var created = await PassengerTicketEndpoints.PurchaseTicket(CreatePassengerClaims(1),
            new PurchaseTicketRequest { RouteId = "ROUTE-100", TicketType = "SingleRide" }, db);
        var ticketDto = Assert.IsType<Created<TicketDto>>(created).Value!;

        // SMARTBUS:TKT:{number}:{passenger}:{route}:{fare}:{expires}:{signature}: change the fare, keep the signature
        var parts = ticketDto.QrPayload.Split(':');
        parts[5] = "1.00";
        var result = await DriverValidatorEndpoints.ValidateQrScan(CreateDriverClaims(1),
            new ValidateQrScanRequest { QrPayload = string.Join(':', parts) }, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.Equal("INVALID_QR", typed.Value!.Code);
    }

    [Fact]
    public async Task ValidateQrScan_PassWithForgedSignature_IsRejectedAndWalletUntouched()
    {
        using var db = CreateDbContext();

        var result = await DriverValidatorEndpoints.ValidateQrScan(CreateDriverClaims(1),
            new ValidateQrScanRequest { QrPayload = "SMARTBUS:PASS:1:NFC-AUTO" }, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.False(typed.Value!.IsValid);
        Assert.Equal("INVALID_QR", typed.Value.Code);
        Assert.Equal(500.00m, (await db.Passengers.FindAsync(1))!.WalletBalance);
        Assert.Empty(db.Tickets);
    }

    [Fact]
    public async Task ValidateQrScan_PassSignedForAnotherPassenger_IsRejected()
    {
        using var db = CreateDbContext();
        // Signature belongs to passenger 2, but the id says passenger 1
        var signature = TicketSecurityHelper.GenerateCommuterPassQr(2).Split(':')[3];

        var result = await DriverValidatorEndpoints.ValidateQrScan(CreateDriverClaims(1),
            new ValidateQrScanRequest { QrPayload = $"SMARTBUS:PASS:1:{signature}" }, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.Equal("INVALID_QR", typed.Value!.Code);
        Assert.Equal(500.00m, (await db.Passengers.FindAsync(1))!.WalletBalance);
    }

    [Theory]
    [InlineData("SL-PASS-0001")]
    [InlineData("PASS-1")]
    public async Task ValidateQrScan_UnsignedLegacyPassCodes_AreRefused(string code)
    {
        using var db = CreateDbContext();

        var result = await DriverValidatorEndpoints.ValidateQrScan(CreateDriverClaims(1),
            new ValidateQrScanRequest { QrPayload = code }, db);

        var typed = Assert.IsType<Ok<TicketValidationResultDto>>(result);
        Assert.False(typed.Value!.IsValid);
        Assert.Equal("INVALID_QR", typed.Value.Code);
        Assert.Equal(500.00m, (await db.Passengers.FindAsync(1))!.WalletBalance);
    }

    [Fact]
    public async Task GetWalletSummary_IncludesSignedCommuterPassQr()
    {
        using var db = CreateDbContext();

        var result = await PassengerTicketEndpoints.GetWalletSummary(CreatePassengerClaims(1), db);

        var qr = Assert.IsType<Ok<WalletSummaryDto>>(result).Value!.CommuterPassQr;
        Assert.Equal(QrSignatureStatus.Valid, TicketSecurityHelper.VerifyQr(qr));
        Assert.Equal(TicketSecurityHelper.GenerateCommuterPassQr(1), qr);
    }

    [Fact]
    public void VerifyQr_ClassifiesPayloads()
    {
        var ticket = TicketSecurityHelper.GenerateQrPayload("TKT-1", 7, "ROUTE-100", 120m, DateTime.UtcNow.AddHours(1));
        var pass = TicketSecurityHelper.GenerateCommuterPassQr(7);

        Assert.Equal(QrSignatureStatus.Valid, TicketSecurityHelper.VerifyQr(ticket));
        Assert.Equal(QrSignatureStatus.Valid, TicketSecurityHelper.VerifyQr("  " + ticket + " "));
        Assert.Equal(QrSignatureStatus.Valid, TicketSecurityHelper.VerifyQr(pass));

        Assert.Equal(QrSignatureStatus.Invalid, TicketSecurityHelper.VerifyQr(Tamper(ticket)));
        Assert.Equal(QrSignatureStatus.Invalid, TicketSecurityHelper.VerifyQr(Tamper(pass)));
        Assert.Equal(QrSignatureStatus.Invalid, TicketSecurityHelper.VerifyQr(ticket + ":extra"));
        Assert.Equal(QrSignatureStatus.Invalid, TicketSecurityHelper.VerifyQr("SMARTBUS:PASS:7"));
        Assert.Equal(QrSignatureStatus.Invalid, TicketSecurityHelper.VerifyQr(pass.Replace(":7:", ":8:")));

        Assert.Equal(QrSignatureStatus.NotSigned, TicketSecurityHelper.VerifyQr("TKT-123"));
        Assert.Equal(QrSignatureStatus.NotSigned, TicketSecurityHelper.VerifyQr("SL-PASS-0007"));
        Assert.Equal(QrSignatureStatus.NotSigned, TicketSecurityHelper.VerifyQr(""));
        Assert.Equal(QrSignatureStatus.NotSigned, TicketSecurityHelper.VerifyQr(null));
    }

    [Fact]
    public async Task GetValidatorShiftHistory_ReturnsShiftStatsAndRecentScans()
    {
        using var db = CreateDbContext();
        var driverPrincipal = CreateDriverClaims(1);

        // Perform a scan
        var passQr = TicketSecurityHelper.GenerateCommuterPassQr(1);
        await DriverValidatorEndpoints.ValidateQrScan(driverPrincipal, new ValidateQrScanRequest { QrPayload = passQr }, db);

        var result = await DriverValidatorEndpoints.GetValidatorShiftHistory(driverPrincipal, db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<ValidatorShiftSummaryDto>>(result);
        Assert.Equal(1, typed.Value!.TotalScansToday);
        Assert.Equal(1, typed.Value.ValidTicketsCount);
        Assert.True(typed.Value.TotalFareCollected > 0m);
        Assert.Single(typed.Value.RecentScans);
    }

    [Fact]
    public void TicketSecurityHelper_GeneratesVerifiableQrAndParsesCorrectly()
    {
        var ticketNum = TicketSecurityHelper.GenerateTicketNumber();
        Assert.StartsWith("TKT-", ticketNum);

        var qr = TicketSecurityHelper.GenerateQrPayload(ticketNum, 42, "ROUTE-100", 120.50m, DateTime.UtcNow.AddHours(24));
        Assert.StartsWith("SMARTBUS:TKT:", qr);

        var (type, id, passengerId) = TicketSecurityHelper.ParseQrScan(qr);
        Assert.Equal("TICKET", type);
        Assert.Equal(ticketNum, id);
        Assert.Equal(42, passengerId);

        var passQr = TicketSecurityHelper.GenerateCommuterPassQr(99);
        var (passType, _, passPassengerId) = TicketSecurityHelper.ParseQrScan(passQr);
        Assert.Equal("PASS", passType);
        Assert.Equal(99, passPassengerId);
    }
}

