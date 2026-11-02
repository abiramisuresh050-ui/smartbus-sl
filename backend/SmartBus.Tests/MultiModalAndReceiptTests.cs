using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.PassengerTransit.DTOs;
using SmartBus.Application.Features.Ticketing.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class MultiModalAndReceiptTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed Route 100 (Panadura -> Moratuwa -> Colombo Fort)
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
            Latitude = 6.7731m,
            Longitude = 79.8816m,
            SequenceOrder = 2
        });

        route100.Stops.Add(new Stop
        {
            StopId = "STOP-100-03",
            RouteId = "ROUTE-100",
            Name = "Colombo Fort Terminal",
            Latitude = 6.9344m,
            Longitude = 79.8540m,
            SequenceOrder = 3
        });

        // Seed Route 750 (Colombo Fort -> Battaramulla -> Athurugiriya)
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

        route750.Stops.Add(new Stop
        {
            StopId = "STOP-750-01",
            RouteId = "ROUTE-750",
            Name = "Colombo Fort Terminal",
            Latitude = 6.9344m,
            Longitude = 79.8540m,
            SequenceOrder = 1
        });

        route750.Stops.Add(new Stop
        {
            StopId = "STOP-750-02",
            RouteId = "ROUTE-750",
            Name = "Battaramulla Stand",
            Latitude = 6.8997m,
            Longitude = 79.9189m,
            SequenceOrder = 2
        });

        context.Routes.AddRange(route100, route750);

        // Seed Passenger
        var passenger = new Passenger
        {
            Id = 55,
            FullName = "Kasun Jayasuriya",
            Email = "kasun.j@example.com",
            NicNumber = "199412345678",
            PhoneNumber = "+94775551234",
            PasswordHash = "hash123",
            WalletBalance = 2500.00m,
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Passengers.Add(passenger);

        // Seed Bus & Driver for validated ticket
        var bus = new Bus
        {
            BusId = "BUS-100-01",
            RegistrationNumber = "WP-NB-8891",
            Capacity = 50,
            IsActive = true,
            CurrentRouteId = "ROUTE-100"
        };
        context.Buses.Add(bus);

        var driver = new Driver
        {
            Id = 1,
            DriverNumber = "DRV-1001",
            FullName = "Sunil Perera",
            ContactNumber = "+94771234567",
            LicenseNumber = "B-883921",
            IsActive = true
        };
        context.Drivers.Add(driver);

        // Seed Validated Ticket
        var ticket = new Ticket
        {
            Id = 101,
            TicketNumber = "TIX-20261102-101",
            PassengerId = 55,
            RouteId = "ROUTE-100",
            OriginStopId = "STOP-100-01",
            DestinationStopId = "STOP-100-03",
            TicketType = "SingleRide",
            FareAmount = 145.00m,
            Status = "Validated",
            QrPayload = "QR-DATA-SECURE-PAYLOAD",
            PurchasedAtUtc = DateTime.UtcNow.AddHours(-3),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(21),
            ValidatedAtUtc = DateTime.UtcNow.AddHours(-2),
            ValidatedByDriverId = 1,
            ValidatedOnBusId = "BUS-100-01"
        };
        context.Tickets.Add(ticket);

        context.SaveChanges();
        return context;
    }

    private ClaimsPrincipal CreatePassengerPrincipal(int passengerId = 55)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, passengerId.ToString()),
            new Claim(ClaimTypes.Role, "Passenger"),
            new Claim(ClaimTypes.Name, "Kasun Jayasuriya")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestPassengerAuth"));
    }

    [Fact]
    public async Task FindRoutes_DirectRoute_ReturnsDirectOptionWithOneLeg()
    {
        using var db = CreateDbContext();

        var result = await PassengerTransitEndpoints.FindRoutes(
            db,
            originQuery: "Panadura",
            destinationQuery: "Moratuwa");

        var okResult = Assert.IsAssignableFrom<Ok<JourneyPlanResponseDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.True(okResult.Value.FoundRoutesCount >= 1);

        var directOpt = okResult.Value.Options.First();
        Assert.False(directOpt.IsTransferTrip);
        Assert.Single(directOpt.Legs);
        Assert.Equal("ROUTE-100", directOpt.Legs[0].RouteId);
        Assert.Equal("Panadura Stand", directOpt.Legs[0].BoardingStop.Name);
        Assert.Equal("Moratuwa Junction", directOpt.Legs[0].AlightingStop.Name);
    }

    [Fact]
    public async Task FindRoutes_DisjointRoutesWithTransferHub_ReturnsMultiLegOption()
    {
        using var db = CreateDbContext();

        // From Moratuwa (Route 100) to Battaramulla (Route 750)
        // Common transfer hub: "Colombo Fort Terminal"
        var result = await PassengerTransitEndpoints.FindRoutes(
            db,
            originQuery: "Moratuwa Junction",
            destinationQuery: "Battaramulla Stand");

        var okResult = Assert.IsAssignableFrom<Ok<JourneyPlanResponseDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.True(okResult.Value.FoundRoutesCount >= 1);

        var transferOpt = okResult.Value.Options.First(o => o.IsTransferTrip);
        Assert.True(transferOpt.IsTransferTrip);
        Assert.Equal("Colombo Fort Terminal", transferOpt.TransferStationName);
        Assert.Equal(2, transferOpt.Legs.Count);

        // Leg 1
        Assert.Equal(1, transferOpt.Legs[0].LegNumber);
        Assert.Equal("ROUTE-100", transferOpt.Legs[0].RouteId);
        Assert.Equal("Moratuwa Junction", transferOpt.Legs[0].BoardingStop.Name);
        Assert.Equal("Colombo Fort Terminal", transferOpt.Legs[0].AlightingStop.Name);

        // Leg 2
        Assert.Equal(2, transferOpt.Legs[1].LegNumber);
        Assert.Equal("ROUTE-750", transferOpt.Legs[1].RouteId);
        Assert.Equal("Colombo Fort Terminal", transferOpt.Legs[1].BoardingStop.Name);
        Assert.Equal("Battaramulla Stand", transferOpt.Legs[1].AlightingStop.Name);
    }

    [Fact]
    public async Task GetPassengerTripHistory_ReturnsAggregateStatsAndTripItems()
    {
        using var db = CreateDbContext();
        var passengerUser = CreatePassengerPrincipal(55);

        var result = await PassengerTicketEndpoints.GetPassengerTripHistory(passengerUser, db);

        var okResult = Assert.IsAssignableFrom<Ok<PassengerTripHistoryResponseDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(1, okResult.Value.TotalTripsCompleted);
        Assert.True(okResult.Value.TotalDistanceTraveledKm > 0);
        Assert.Equal(145.00m, okResult.Value.TotalFareSpentLkr);

        Assert.Single(okResult.Value.Trips);
        var trip = okResult.Value.Trips[0];
        Assert.Equal(101, trip.TicketId);
        Assert.Equal("100", trip.RouteNumber);
        Assert.Equal("Validated", trip.Status);
        Assert.Equal("Sunil Perera", trip.ValidatedByDriverName);
        Assert.Equal("WP-NB-8891", trip.ValidatedOnBusRegistration);
        Assert.True(trip.HasTaxReceipt);
    }

    [Fact]
    public async Task GetTransitTaxReceipt_ReturnsOfficialReceiptWithSecuritySeal()
    {
        using var db = CreateDbContext();
        var passengerUser = CreatePassengerPrincipal(55);

        var result = await PassengerTicketEndpoints.GetTransitTaxReceipt(101, passengerUser, db);

        var okResult = Assert.IsAssignableFrom<Ok<TransitTaxReceiptDto>>(result);
        Assert.NotNull(okResult.Value);

        var receipt = okResult.Value;
        Assert.StartsWith("REC-", receipt.ReceiptNumber);
        Assert.Equal("TIX-20261102-101", receipt.TicketNumber);
        Assert.Equal("Kasun Jayasuriya", receipt.PassengerName);
        Assert.Equal("100", receipt.RouteNumber);
        Assert.Equal(145.00m, receipt.TotalPaidLkr);
        Assert.Equal("WP-NB-8891", receipt.ValidatedOnBusRegistration);
        Assert.Equal("Sunil Perera", receipt.DriverName);
        Assert.NotEmpty(receipt.SecurityValidationSeal);
        Assert.True(receipt.IsOfficialGovtValid);
    }

    [Fact]
    public async Task GetTransitTaxReceipt_NotFound_WhenTicketBelongsToOtherPassenger()
    {
        using var db = CreateDbContext();
        var otherPassengerUser = CreatePassengerPrincipal(999);

        var result = await PassengerTicketEndpoints.GetTransitTaxReceipt(101, otherPassengerUser, db);

        var notFoundResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, notFoundResult.StatusCode);
    }
}

