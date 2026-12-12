using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Analytics.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class AdminAnalyticsTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // 1. Seed Routes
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
            SequenceOrder = 1
        });

        route100.Stops.Add(new Stop
        {
            StopId = "STOP-100-02",
            RouteId = "ROUTE-100",
            Name = "Moratuwa Junction",
            SequenceOrder = 2
        });

        context.Routes.Add(route100);

        // 2. Seed Buses
        var bus1 = new Bus
        {
            BusId = "BUS-100-01",
            RegistrationNumber = "WP-ND-4521",
            Capacity = 54,
            IsActive = true,
            CurrentRouteId = "ROUTE-100",
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Buses.Add(bus1);

        // 3. Seed Driver
        var driver = new Driver
        {
            Id = 1,
            DriverNumber = "DRV-100-01",
            FullName = "Nuwan Driver",
            IsActive = true,
            AssignedBusId = "BUS-100-01",
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Drivers.Add(driver);

        // 4. Seed Schedules
        var sched1 = new Schedule
        {
            Id = 1,
            RouteId = "ROUTE-100",
            BusId = "BUS-100-01",
            DriverId = 1,
            DepartureTime = new TimeSpan(8, 0, 0),
            ArrivalTime = new TimeSpan(9, 15, 0),
            Status = "Completed",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var sched2 = new Schedule
        {
            Id = 2,
            RouteId = "ROUTE-100",
            BusId = "BUS-100-01",
            DriverId = 1,
            DepartureTime = new TimeSpan(10, 0, 0),
            ArrivalTime = new TimeSpan(11, 15, 0),
            Status = "Active",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Schedules.AddRange(sched1, sched2);

        // 5. Seed Occupancy Logs
        context.OccupancyLogs.Add(new OccupancyLog
        {
            LogId = 1,
            BusId = "BUS-100-01",
            InCount = 35,
            OutCount = 10,
            CurrentOccupancy = 25,
            OccupancyRate = 46.0m,
            CrowdLevel = "Moderate",
            RecordedAtUtc = DateTime.UtcNow
        });

        // 6. Seed Tickets
        context.Tickets.AddRange(
            new Ticket
            {
                TicketNumber = "TKT-ANALYTICS-01",
                PassengerId = 1,
                RouteId = "ROUTE-100",
                TicketType = "SingleRide",
                FareAmount = 120.00m,
                Status = "Validated",
                ValidatedAtUtc = DateTime.UtcNow,
                ValidatedByDriverId = 1,
                ValidatedOnBusId = "BUS-100-01",
                PurchasedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
            },
            new Ticket
            {
                TicketNumber = "TKT-ANALYTICS-02",
                PassengerId = 1,
                RouteId = "ROUTE-100",
                TicketType = "DayPass",
                FareAmount = 350.00m,
                Status = "Active",
                PurchasedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
            }
        );

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task GetAnalyticsOverview_ReturnsKPIsAccurately()
    {
        using var db = CreateDbContext();

        var result = await AdminAnalyticsEndpoints.GetAnalyticsOverview(db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<AnalyticsOverviewDto>>(result);
        Assert.True(typed.Value!.TotalPassengersToday >= 1);
        Assert.Equal(470.00m, typed.Value.TotalRevenueTodayLkr); // 120 + 350 = 470
        Assert.Equal(1, typed.Value.TotalBusesCount);
        Assert.Equal(1, typed.Value.ActiveBusesCount);
        Assert.Equal(100.0m, typed.Value.FleetUtilizationPercent);
        Assert.Equal(2, typed.Value.TotalScheduledTripsToday);
        Assert.Equal(1, typed.Value.CompletedTripsToday);
        Assert.Equal(1, typed.Value.ActiveTripsNow);
        Assert.Equal(46.0m, typed.Value.AverageFleetOccupancyRate); // stored as a percentage
    }

    [Fact]
    public async Task GetCrowdingHeatmaps_ReturnsRouteMetricsAndBottlenecks()
    {
        using var db = CreateDbContext();

        var result = await AdminAnalyticsEndpoints.GetCrowdingHeatmaps(db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<CorridorCrowdingAnalyticsDto>>(result);
        Assert.NotEmpty(typed.Value!.RouteMetrics);
        Assert.Equal("ROUTE-100", typed.Value.RouteMetrics[0].RouteId);
        Assert.Equal("100", typed.Value.RouteMetrics[0].RouteNumber);
        Assert.Equal(46.0m, typed.Value.RouteMetrics[0].AverageOccupancyRate);
        Assert.NotEmpty(typed.Value.TopStationBottlenecks);
        Assert.NotNull(typed.Value.CrowdDistribution);
    }

    [Fact]
    public async Task GetCrowdingHeatmaps_WithRouteFilter_ReturnsSpecificCorridorMetrics()
    {
        using var db = CreateDbContext();

        var result = await AdminAnalyticsEndpoints.GetCrowdingHeatmaps(db, routeId: "ROUTE-100");

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<CorridorCrowdingAnalyticsDto>>(result);
        Assert.Single(typed.Value!.RouteMetrics);
        Assert.Equal("ROUTE-100", typed.Value.RouteMetrics[0].RouteId);
    }

    [Fact]
    public async Task GetPeakHourlyLoad_ReturnsFullOperatingHoursCurve()
    {
        using var db = CreateDbContext();

        var result = await AdminAnalyticsEndpoints.GetPeakHourlyLoad(db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<List<HourlyPeakLoadDto>>>(result);
        Assert.Equal(17, typed.Value!.Count); // Hours 6 through 22 = 17 points
        Assert.Contains(typed.Value, p => p.Hour == 8 && p.IsPeakPeriod);
        Assert.Contains(typed.Value, p => p.Hour == 18 && p.IsPeakPeriod);
    }

    [Fact]
    public async Task GetRevenueBreakdown_ReturnsTrendAndCategories()
    {
        using var db = CreateDbContext();

        var result = await AdminAnalyticsEndpoints.GetRevenueBreakdown(db, period: "7d");

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<RevenueAnalyticsDto>>(result);
        Assert.Equal(470.00m, typed.Value!.TotalRevenueLkr);
        Assert.Equal(2, typed.Value.TotalTicketsSold);
        Assert.Equal(7, typed.Value.DailyTrend.Count);
        Assert.NotEmpty(typed.Value.RouteRevenue);
        Assert.NotEmpty(typed.Value.PaymentCategories);
        Assert.NotEmpty(typed.Value.TicketTypeBreakdown);
    }

    [Fact]
    public async Task GetDriverCompliance_ReturnsDriverAdherenceMetrics()
    {
        using var db = CreateDbContext();

        var result = await AdminAnalyticsEndpoints.GetDriverCompliance(db);

        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var typed = Assert.IsType<Ok<DriverComplianceDto>>(result);
        Assert.Equal(1, typed.Value!.TotalDriversCount);
        Assert.Equal(1, typed.Value.ActiveDriversToday);
        Assert.Single(typed.Value.Drivers);
        Assert.Equal("Nuwan Driver", typed.Value.Drivers[0].FullName);
        Assert.Equal(1, typed.Value.Drivers[0].CompletedShifts);
    }
}

