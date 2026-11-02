using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Simulation;
using SmartBus.Application.Features.Simulation.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class FleetSimulationTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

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
            Name = "Borella Junction",
            Latitude = 6.9147m,
            Longitude = 79.8778m,
            SequenceOrder = 2
        });

        route750.Stops.Add(new Stop
        {
            StopId = "STOP-750-03",
            RouteId = "ROUTE-750",
            Name = "Battaramulla Stand",
            Latitude = 6.8997m,
            Longitude = 79.9189m,
            SequenceOrder = 3
        });

        context.Routes.Add(route750);

        // Seed 2 active buses
        var bus1 = new Bus
        {
            BusId = "BUS-750-01",
            RegistrationNumber = "WP-NB-8891",
            Capacity = 50,
            IsActive = true,
            CurrentRouteId = "ROUTE-750",
            Model = "Lanka Ashok Leyland Viking",
            CreatedAtUtc = DateTime.UtcNow
        };

        var bus2 = new Bus
        {
            BusId = "BUS-750-02",
            RegistrationNumber = "WP-ND-1029",
            Capacity = 45,
            IsActive = true,
            CurrentRouteId = "ROUTE-750",
            Model = "Yutong Cityliner",
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Buses.AddRange(bus1, bus2);
        context.SaveChanges();

        return context;
    }

    [Fact]
    public void GetStatus_Initial_ReturnsStoppedStateWithDefaults()
    {
        var service = new FleetSimulationService();
        var status = service.GetStatus();

        Assert.NotNull(status);
        Assert.False(status.IsRunning);
        Assert.Equal("Normal", status.ActiveScenario);
        Assert.Equal(3, status.TickIntervalSeconds);
        Assert.Equal(0, status.TotalTicksElapsed);
    }

    [Fact]
    public void StartAndStop_UpdatesRunningStateAndParameters()
    {
        var service = new FleetSimulationService();

        service.Start(5, "MorningPeakRush");
        var runningStatus = service.GetStatus();

        Assert.True(runningStatus.IsRunning);
        Assert.Equal(5, runningStatus.TickIntervalSeconds);
        Assert.Equal("MorningPeakRush", runningStatus.ActiveScenario);

        service.Stop();
        var stoppedStatus = service.GetStatus();

        Assert.False(stoppedStatus.IsRunning);
    }

    [Fact]
    public async Task ExecuteTick_WithActiveBuses_GeneratesGpsPingsAndProgresses()
    {
        using var db = CreateDbContext();
        var service = new FleetSimulationService();

        var result = await service.ExecuteTickAsync(db, "Normal");

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(1, result.TickIndex);
        Assert.Equal(2, result.BusesUpdated);
        Assert.Equal(2, result.PingsRecorded);

        var gpsCount = await db.GpsLocations.CountAsync();
        Assert.Equal(2, gpsCount);

        var status = service.GetStatus();
        Assert.Equal(2, status.BusesSimulatedCount);
        Assert.Equal(2, status.TotalPingsGenerated);
    }

    [Fact]
    public async Task ExecuteTick_MorningPeakRush_SetsPeakParameters()
    {
        using var db = CreateDbContext();
        var service = new FleetSimulationService();

        var result = await service.ExecuteTickAsync(db, "MorningPeakRush");

        Assert.True(result.Success);

        var status = service.GetStatus();
        Assert.Equal(2, status.ActiveBuses.Count);

        foreach (var bus in status.ActiveBuses)
        {
            Assert.True(bus.SpeedKmh >= 15m && bus.SpeedKmh <= 35m);
        }
    }

    [Fact]
    public async Task ExecuteTick_BreakdownAlertScenario_HaltsOneBus()
    {
        using var db = CreateDbContext();
        var service = new FleetSimulationService();

        // Run tick with BreakdownAlert scenario
        var result = await service.ExecuteTickAsync(db, "BreakdownAlert");

        Assert.True(result.Success);

        var status = service.GetStatus();
        var breakdownBus = status.ActiveBuses.FirstOrDefault(b => b.BusId.EndsWith("1"));

        Assert.NotNull(breakdownBus);
        Assert.Equal("Breakdown", breakdownBus.State);
        Assert.Equal(0m, breakdownBus.SpeedKmh);
    }

    [Fact]
    public async Task ResetFleet_InitializesFleetAcrossStationsAndPingsDatabase()
    {
        using var db = CreateDbContext();
        var service = new FleetSimulationService();

        var resetResult = await service.ResetFleetAsync(db);

        Assert.NotNull(resetResult);
        Assert.True(resetResult.Success);
        Assert.Equal(2, resetResult.BusesUpdated);

        var status = service.GetStatus();
        Assert.Equal(2, status.BusesSimulatedCount);
        Assert.Equal(0, status.TotalTicksElapsed);

        var pingsInDb = await db.GpsLocations.CountAsync();
        Assert.True(pingsInDb >= 2);
    }

    [Fact]
    public void AdminSimulationEndpoints_GetStatus_ReturnsOk()
    {
        var service = new FleetSimulationService();
        var result = AdminSimulationEndpoints.GetSimulationStatus(service);

        var okResult = Assert.IsAssignableFrom<Ok<SimulationStatusDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.False(okResult.Value.IsRunning);
    }

    [Fact]
    public void AdminSimulationEndpoints_StartAndStop_ReturnsOk()
    {
        var service = new FleetSimulationService();

        var startResult = AdminSimulationEndpoints.StartSimulation(
            new SimulationControlRequest { IntervalSeconds = 4, Scenario = "HeavyRain" },
            service);

        var okStart = Assert.IsAssignableFrom<IStatusCodeHttpResult>(startResult);
        Assert.Equal(StatusCodes.Status200OK, okStart.StatusCode);
        Assert.True(service.GetStatus().IsRunning);
        Assert.Equal("HeavyRain", service.GetStatus().ActiveScenario);

        var stopResult = AdminSimulationEndpoints.StopSimulation(service);
        var okStop = Assert.IsAssignableFrom<IStatusCodeHttpResult>(stopResult);
        Assert.Equal(StatusCodes.Status200OK, okStop.StatusCode);
        Assert.False(service.GetStatus().IsRunning);
    }

    [Fact]
    public async Task AdminSimulationEndpoints_ExecuteManualTick_ReturnsOkWithStats()
    {
        using var db = CreateDbContext();
        var service = new FleetSimulationService();

        var result = await AdminSimulationEndpoints.ExecuteManualTick(
            new SimulationControlRequest { Scenario = "Normal" },
            service,
            db);

        var okResult = Assert.IsAssignableFrom<Ok<SimulationTickResultDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.True(okResult.Value.Success);
        Assert.Equal(2, okResult.Value.BusesUpdated);
    }

    [Fact]
    public void AdminSimulationEndpoints_ChangeScenario_ValidatesAndSwitches()
    {
        var service = new FleetSimulationService();

        // Bad request when empty
        var badResult = AdminSimulationEndpoints.ChangeScenario(
            new SimulationControlRequest { Scenario = "" },
            service);
        var badStatusCode = Assert.IsAssignableFrom<IStatusCodeHttpResult>(badResult);
        Assert.Equal(StatusCodes.Status400BadRequest, badStatusCode.StatusCode);

        // Good request
        var goodResult = AdminSimulationEndpoints.ChangeScenario(
            new SimulationControlRequest { Scenario = "SevereCongestion" },
            service);
        var goodStatusCode = Assert.IsAssignableFrom<IStatusCodeHttpResult>(goodResult);
        Assert.Equal(StatusCodes.Status200OK, goodStatusCode.StatusCode);
        Assert.Equal("SevereCongestion", service.GetStatus().ActiveScenario);
    }

    [Fact]
    public async Task AdminSimulationEndpoints_ResetFleet_ReturnsOk()
    {
        using var db = CreateDbContext();
        var service = new FleetSimulationService();

        var result = await AdminSimulationEndpoints.ResetFleetSimulation(service, db);

        var okResult = Assert.IsAssignableFrom<Ok<SimulationTickResultDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.True(okResult.Value.Success);
        Assert.Equal(2, okResult.Value.BusesUpdated);
    }
}

