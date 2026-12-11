using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Incidents.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class DriverIncidentEndpoints
{
    public static IEndpointRouteBuilder MapDriverIncidentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/driver/incidents")
            .RequireAuthorization("RequireDriverRole")
            .WithTags("Driver Incident & Emergency Dispatch");

        group.MapPost("/sos", TriggerDriverSos)
            .WithName("TriggerDriverSos")
            .WithSummary("Trigger instant emergency SOS panic signal to transit dispatch");

        group.MapPost("/report", ReportDriverIncident)
            .WithName("ReportDriverIncident")
            .WithSummary("Submit operational incident report (breakdown, delay, accident)");

        return app;
    }

    public static async Task<IResult> TriggerDriverSos(
        [FromBody] DriverSosRequest? request,
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        var driverClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(driverClaim, out var driverId))
        {
            return Results.Unauthorized();
        }

        var driver = await db.Drivers
            .Include(d => d.AssignedBus)
            .FirstOrDefaultAsync(d => d.Id == driverId);

        if (driver is null)
        {
            return Results.NotFound(new { message = "Driver profile not found." });
        }

        var incidentId = $"SOS-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
        var busReg = driver.AssignedBus?.RegistrationNumber ?? "Unassigned Bus";

        var incident = new TransitIncident
        {
            IncidentId = incidentId,
            Title = $"🚨 EMERGENCY SOS: Driver {driver.FullName} ({driver.DriverNumber})",
            Description = !string.IsNullOrWhiteSpace(request?.Description)
                ? request.Description.Trim()
                : $"Emergency panic distress signal triggered by driver {driver.FullName} on bus {busReg}.",
            IncidentType = "Emergency",
            Severity = "Critical",
            Status = "Active",
            ReportedByDriverId = driver.Id,
            AffectedBusId = driver.AssignedBusId,
            AffectedRouteId = driver.AssignedBus?.CurrentRouteId,
            Latitude = request?.Latitude,
            Longitude = request?.Longitude,
            ExpectedDelayMinutes = 30,
            IsPublicBroadcast = false,
            ReportedAtUtc = DateTime.UtcNow
        };

        db.Incidents.Add(incident);

        // Also record emergency GPS ping if coordinates supplied
        if (request?.Latitude.HasValue == true && request?.Longitude.HasValue == true && driver.AssignedBusId != null)
        {
            db.GpsLocations.Add(new GpsLocation
            {
                BusId = driver.AssignedBusId,
                Latitude = Math.Round(request.Latitude.Value, 6),
                Longitude = Math.Round(request.Longitude.Value, 6),
                SpeedKmh = 0m,
                RecordedAtUtc = DateTime.UtcNow,
                Source = GpsSource.Driver
            });
        }

        await db.SaveChangesAsync();

        return Results.Created($"/api/admin/incidents/{incident.IncidentId}", new
        {
            message = "EMERGENCY SOS SIGNAL TRANSMITTED TO FLEET CONTROL CENTER.",
            incidentId = incident.IncidentId,
            severity = "Critical",
            status = "Active",
            timestampUtc = incident.ReportedAtUtc
        });
    }

    public static async Task<IResult> ReportDriverIncident(
        [FromBody] DriverReportIncidentRequest request,
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        var driverClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(driverClaim, out var driverId))
        {
            return Results.Unauthorized();
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Description))
        {
            return Results.BadRequest(new { message = "Title and description are required for incident report." });
        }

        var driver = await db.Drivers
            .Include(d => d.AssignedBus)
            .FirstOrDefaultAsync(d => d.Id == driverId);

        if (driver is null)
        {
            return Results.NotFound(new { message = "Driver profile not found." });
        }

        var incidentId = $"REP-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
        var incident = new TransitIncident
        {
            IncidentId = incidentId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            IncidentType = string.IsNullOrWhiteSpace(request.IncidentType) ? "Breakdown" : request.IncidentType.Trim(),
            Severity = request.IncidentType == "Accident" ? "High" : "Medium",
            Status = "Active",
            ReportedByDriverId = driver.Id,
            AffectedBusId = driver.AssignedBusId,
            AffectedRouteId = driver.AssignedBus?.CurrentRouteId,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            ExpectedDelayMinutes = request.ExpectedDelayMinutes ?? 15,
            IsPublicBroadcast = false,
            ReportedAtUtc = DateTime.UtcNow
        };

        db.Incidents.Add(incident);
        await db.SaveChangesAsync();

        return Results.Created($"/api/admin/incidents/{incident.IncidentId}", new
        {
            message = "Incident report filed successfully.",
            incidentId = incident.IncidentId
        });
    }
}
