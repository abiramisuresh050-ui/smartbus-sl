using Microsoft.AspNetCore.Mvc;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Simulation;
using SmartBus.Application.Features.Simulation.DTOs;

namespace SmartBus.API.Endpoints;

public static class AdminSimulationEndpoints
{
    public static IEndpointRouteBuilder MapAdminSimulationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/simulation")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Fleet Live Simulation Engine");

        group.MapGet("/status", GetSimulationStatus)
            .WithName("GetSimulationStatus")
            .WithSummary("Get real-time fleet simulation status, scenario, and active buses");

        group.MapPost("/start", StartSimulation)
            .WithName("StartSimulation")
            .WithSummary("Start continuous background fleet simulation loop");

        group.MapPost("/stop", StopSimulation)
            .WithName("StopSimulation")
            .WithSummary("Pause continuous fleet simulation loop");

        group.MapPost("/tick", ExecuteManualTick)
            .WithName("ExecuteManualTick")
            .WithSummary("Manually step 1 simulation tick along route waypoints");

        group.MapPost("/scenario", ChangeScenario)
            .WithName("ChangeSimulationScenario")
            .WithSummary("Switch simulation scenario (Normal, MorningPeakRush, EveningPeakRush, SevereCongestion, HeavyRain, BreakdownAlert)");

        group.MapPost("/reset", ResetFleetSimulation)
            .WithName("ResetFleetSimulation")
            .WithSummary("Reset bus fleet positions staggered evenly across route stations");

        return app;
    }

    public static IResult GetSimulationStatus(IFleetSimulationService simulationService)
    {
        var status = simulationService.GetStatus();
        return Results.Ok(status);
    }

    public static IResult StartSimulation(
        [FromBody] SimulationControlRequest? request,
        IFleetSimulationService simulationService)
    {
        var interval = request?.IntervalSeconds ?? 3;
        var scenario = request?.Scenario ?? "Normal";

        simulationService.Start(interval, scenario);

        return Results.Ok(new
        {
            message = $"Fleet simulation started ({interval}s interval, scenario '{scenario}').",
            status = simulationService.GetStatus()
        });
    }

    public static IResult StopSimulation(IFleetSimulationService simulationService)
    {
        simulationService.Stop();
        return Results.Ok(new
        {
            message = "Fleet simulation paused.",
            status = simulationService.GetStatus()
        });
    }

    public static async Task<IResult> ExecuteManualTick(
        [FromBody] SimulationControlRequest? request,
        IFleetSimulationService simulationService,
        IApplicationDbContext db)
    {
        var result = await simulationService.ExecuteTickAsync(db, request?.Scenario);
        return Results.Ok(result);
    }

    public static IResult ChangeScenario(
        [FromBody] SimulationControlRequest request,
        IFleetSimulationService simulationService)
    {
        if (string.IsNullOrWhiteSpace(request?.Scenario))
        {
            return Results.BadRequest(new { message = "Scenario identifier is required." });
        }

        simulationService.SetScenario(request.Scenario);
        return Results.Ok(new
        {
            message = $"Simulation scenario switched to '{request.Scenario}'.",
            status = simulationService.GetStatus()
        });
    }

    public static async Task<IResult> ResetFleetSimulation(
        IFleetSimulationService simulationService,
        IApplicationDbContext db)
    {
        var result = await simulationService.ResetFleetAsync(db);
        return Results.Ok(result);
    }
}

