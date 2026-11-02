using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Incidents.DTOs;
using SmartBus.Domain.Entities;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.API.Endpoints;

public static class AdminIncidentEndpoints
{
    public static IEndpointRouteBuilder MapAdminIncidentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/incidents")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Incident & Emergency Dispatch");

        group.MapGet("/", GetIncidents)
            .WithName("GetAdminIncidents")
            .WithSummary("Query all transit incidents with status, severity, and route filters");

        group.MapGet("/{id}", GetIncidentById)
            .WithName("GetAdminIncidentById")
            .WithSummary("Retrieve specific incident details");

        group.MapPost("/", CreateIncident)
            .WithName("CreateAdminIncident")
            .WithSummary("Log new incident or public passenger service disruption notice");

        group.MapPut("/{id}", UpdateIncident)
            .WithName("UpdateAdminIncident")
            .WithSummary("Update incident status, resolution notes, and public broadcast settings");

        group.MapDelete("/{id}", DeleteIncident)
            .WithName("DeleteAdminIncident")
            .WithSummary("Delete or archive transit incident");

        return app;
    }

    public static async Task<IResult> GetIncidents(
        IApplicationDbContext db,
        [FromQuery] string? status = null,
        [FromQuery] string? severity = null,
        [FromQuery] string? routeId = null)
    {
        var query = db.Incidents
            .AsNoTracking()
            .Include(i => i.AffectedRoute)
            .Include(i => i.AffectedBus)
            .Include(i => i.ReportedByDriver)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && status.ToLower() != "all")
        {
            query = query.Where(i => i.Status.ToLower() == status.Trim().ToLower());
        }

        if (!string.IsNullOrWhiteSpace(severity) && severity.ToLower() != "all")
        {
            query = query.Where(i => i.Severity.ToLower() == severity.Trim().ToLower());
        }

        if (!string.IsNullOrWhiteSpace(routeId))
        {
            query = query.Where(i => i.AffectedRouteId == routeId.Trim());
        }

        var incidents = await query
            .OrderByDescending(i => i.ReportedAtUtc)
            .Select(i => new TransitIncidentDto
            {
                IncidentId = i.IncidentId,
                Title = i.Title,
                Description = i.Description,
                IncidentType = i.IncidentType,
                Severity = i.Severity,
                Status = i.Status,
                AffectedRouteId = i.AffectedRouteId,
                AffectedRouteNumber = i.AffectedRoute != null ? i.AffectedRoute.RouteNumber : null,
                AffectedRouteName = i.AffectedRoute != null ? $"{i.AffectedRoute.Origin} → {i.AffectedRoute.Destination}" : null,
                AffectedBusId = i.AffectedBusId,
                AffectedBusRegistration = i.AffectedBus != null ? i.AffectedBus.RegistrationNumber : null,
                ReportedByDriverId = i.ReportedByDriverId,
                ReportedByDriverName = i.ReportedByDriver != null ? i.ReportedByDriver.FullName : null,
                Latitude = i.Latitude,
                Longitude = i.Longitude,
                ExpectedDelayMinutes = i.ExpectedDelayMinutes,
                IsPublicBroadcast = i.IsPublicBroadcast,
                BroadcastHeadline = i.BroadcastHeadline,
                ResolutionNotes = i.ResolutionNotes,
                ReportedAtUtc = i.ReportedAtUtc,
                ResolvedAtUtc = i.ResolvedAtUtc
            })
            .ToListAsync();

        return Results.Ok(incidents);
    }

    public static async Task<IResult> GetIncidentById(string id, IApplicationDbContext db)
    {
        var i = await db.Incidents
            .AsNoTracking()
            .Include(i => i.AffectedRoute)
            .Include(i => i.AffectedBus)
            .Include(i => i.ReportedByDriver)
            .FirstOrDefaultAsync(i => i.IncidentId == id);

        if (i is null)
        {
            return Results.NotFound(new { message = $"Incident '{id}' not found." });
        }

        var dto = new TransitIncidentDto
        {
            IncidentId = i.IncidentId,
            Title = i.Title,
            Description = i.Description,
            IncidentType = i.IncidentType,
            Severity = i.Severity,
            Status = i.Status,
            AffectedRouteId = i.AffectedRouteId,
            AffectedRouteNumber = i.AffectedRoute?.RouteNumber,
            AffectedRouteName = i.AffectedRoute != null ? $"{i.AffectedRoute.Origin} → {i.AffectedRoute.Destination}" : null,
            AffectedBusId = i.AffectedBusId,
            AffectedBusRegistration = i.AffectedBus?.RegistrationNumber,
            ReportedByDriverId = i.ReportedByDriverId,
            ReportedByDriverName = i.ReportedByDriver?.FullName,
            Latitude = i.Latitude,
            Longitude = i.Longitude,
            ExpectedDelayMinutes = i.ExpectedDelayMinutes,
            IsPublicBroadcast = i.IsPublicBroadcast,
            BroadcastHeadline = i.BroadcastHeadline,
            ResolutionNotes = i.ResolutionNotes,
            ReportedAtUtc = i.ReportedAtUtc,
            ResolvedAtUtc = i.ResolvedAtUtc
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> CreateIncident(
        [FromBody] CreateIncidentRequest request,
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Description))
        {
            return Results.BadRequest(new { message = "Title and description are required to log an incident." });
        }

        var adminId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var incidentId = $"INC-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

        var incident = new TransitIncident
        {
            IncidentId = incidentId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            IncidentType = string.IsNullOrWhiteSpace(request.IncidentType) ? "Breakdown" : request.IncidentType.Trim(),
            Severity = string.IsNullOrWhiteSpace(request.Severity) ? "Medium" : request.Severity.Trim(),
            Status = "Active",
            AffectedRouteId = string.IsNullOrWhiteSpace(request.AffectedRouteId) ? null : request.AffectedRouteId.Trim(),
            AffectedBusId = string.IsNullOrWhiteSpace(request.AffectedBusId) ? null : request.AffectedBusId.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            ExpectedDelayMinutes = request.ExpectedDelayMinutes,
            IsPublicBroadcast = request.IsPublicBroadcast,
            BroadcastHeadline = request.BroadcastHeadline?.Trim(),
            ReportedAtUtc = DateTime.UtcNow,
            UpdatedByAdminId = adminId
        };

        db.Incidents.Add(incident);
        await db.SaveChangesAsync();

        return Results.Created($"/api/admin/incidents/{incident.IncidentId}", new
        {
            message = "Transit incident logged successfully.",
            incidentId = incident.IncidentId
        });
    }

    public static async Task<IResult> UpdateIncident(
        string id,
        [FromBody] UpdateIncidentRequest request,
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        var incident = await db.Incidents.FirstOrDefaultAsync(i => i.IncidentId == id);
        if (incident is null)
        {
            return Results.NotFound(new { message = $"Incident '{id}' not found." });
        }

        var adminId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            incident.Status = request.Status.Trim();
            if (request.Status.Equals("Resolved", StringComparison.OrdinalIgnoreCase))
            {
                incident.ResolvedAtUtc = DateTime.UtcNow;
            }
        }

        if (!string.IsNullOrWhiteSpace(request.Severity))
        {
            incident.Severity = request.Severity.Trim();
        }

        if (request.ExpectedDelayMinutes.HasValue)
        {
            incident.ExpectedDelayMinutes = request.ExpectedDelayMinutes.Value;
        }

        if (request.IsPublicBroadcast.HasValue)
        {
            incident.IsPublicBroadcast = request.IsPublicBroadcast.Value;
        }

        if (request.BroadcastHeadline != null)
        {
            incident.BroadcastHeadline = request.BroadcastHeadline.Trim();
        }

        if (request.ResolutionNotes != null)
        {
            incident.ResolutionNotes = request.ResolutionNotes.Trim();
        }

        incident.UpdatedByAdminId = adminId;
        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = $"Incident '{id}' updated successfully.",
            status = incident.Status
        });
    }

    public static async Task<IResult> DeleteIncident(string id, IApplicationDbContext db)
    {
        var incident = await db.Incidents.FirstOrDefaultAsync(i => i.IncidentId == id);
        if (incident is null)
        {
            return Results.NotFound(new { message = $"Incident '{id}' not found." });
        }

        db.Incidents.Remove(incident);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = $"Incident '{id}' deleted successfully." });
    }
}

