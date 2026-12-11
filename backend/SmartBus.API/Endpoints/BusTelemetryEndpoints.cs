using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Telemetry.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class BusTelemetryEndpoints
{
    public static IEndpointRouteBuilder MapBusTelemetryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/buses")
            .WithTags("Bus Telemetry & Edge Ingestion");

        var configuration = app.ServiceProvider.GetRequiredService<IConfiguration>();

        // Edge Computer Vision Occupancy Ingestion (edge devices only: X-API-KEY)
        group.MapPost("/{busId}/occupancy", IngestOccupancyTelemetry)
            .AddEndpointFilter(new EdgeApiKeyFilter(configuration))
            .WithName("IngestOccupancyTelemetry")
            .WithSummary("Ingest real-time passenger crowd occupancy telemetry from edge computer vision nodes");

        // Query Latest Bus Occupancy (any signed-in Admin, Driver or Passenger)
        group.MapGet("/{busId}/occupancy", GetLatestBusOccupancy)
            .RequireAuthorization()
            .WithName("GetLatestBusOccupancy")
            .WithSummary("Retrieve the latest passenger occupancy, capacity, and crowd classification for a bus");

        // Edge GPS Location Ingestion (edge devices only: X-API-KEY)
        group.MapPost("/{busId}/location", IngestLocationTelemetry)
            .AddEndpointFilter(new EdgeApiKeyFilter(configuration))
            .WithName("IngestLocationTelemetry")
            .WithSummary("Ingest real-time GPS coordinate and velocity telemetry from transit edge nodes");

        // Terminal Turnaround / Driver Calibration Reset
        // (X-API-KEY, or a signed-in Admin/Driver from the dashboards)
        group.MapPost("/{busId}/reset-occupancy", ResetBusOccupancy)
            .AddEndpointFilter(new EdgeApiKeyFilter(configuration, allowStaffUsers: true))
            .WithName("ResetBusOccupancy")
            .WithSummary("Reset bus passenger occupancy to zero at route terminals or via manual calibration");

        return app;
    }

    public static async Task<IResult> IngestOccupancyTelemetry(
        string busId,
        [FromBody] BusOccupancyTelemetryRequest request,
        IApplicationDbContext db)
    {
        var cleanBusId = busId?.Trim() ?? string.Empty;
        var bus = await db.Buses.FirstOrDefaultAsync(b => b.BusId == cleanBusId);

        if (bus == null)
        {
            return Results.NotFound(new { message = $"Bus with ID '{busId}' was not found." });
        }

        var latestOcc = await db.OccupancyLogs
            .Where(o => o.BusId == cleanBusId)
            .OrderByDescending(o => o.RecordedAtUtc)
            .FirstOrDefaultAsync();

        // 1. Calculate Raw Net Occupancy
        int rawOccupancy;
        if (request.CurrentOccupancy.HasValue)
        {
            rawOccupancy = request.CurrentOccupancy.Value;
        }
        else if (request.InDelta.HasValue || request.OutDelta.HasValue)
        {
            int baseOcc = latestOcc?.CurrentOccupancy ?? 0;
            rawOccupancy = baseOcc + (request.InDelta ?? 0) - (request.OutDelta ?? 0);
        }
        else if (request.InCount.HasValue || request.OutCount.HasValue)
        {
            rawOccupancy = (request.InCount ?? 0) - (request.OutCount ?? 0);
        }
        else
        {
            rawOccupancy = latestOcc?.CurrentOccupancy ?? 0;
        }

        // 2. Clamping Safety: Net occupancy can NEVER be negative, bounded by physical capacity with standees
        int capacity = bus.Capacity > 0 ? bus.Capacity : 54;
        int maxLicensedCapacity = (int)Math.Round(capacity * 1.3m); // 30% standee allowance
        int verifiedOccupancy = Math.Max(0, Math.Min(maxLicensedCapacity, rawOccupancy));

        // 3. Occupancy Rate Calculation
        decimal occupancyRate = Math.Round((decimal)verifiedOccupancy / capacity * 100.0m, 1);

        // 4. Hysteresis Crowd Density Classification
        string previousCrowdLevel = latestOcc?.CrowdLevel ?? "Low";
        string crowdLevel = ClassifyCrowdLevelWithHysteresis(occupancyRate, previousCrowdLevel);

        int totalIn = request.InCount ?? ((latestOcc?.InCount ?? 0) + (request.InDelta ?? 0));
        int totalOut = request.OutCount ?? ((latestOcc?.OutCount ?? 0) + (request.OutDelta ?? 0));

        var now = request.TimestampUtc ?? DateTime.UtcNow;

        var log = new OccupancyLog
        {
            BusId = cleanBusId,
            InCount = totalIn,
            OutCount = totalOut,
            CurrentOccupancy = verifiedOccupancy,
            OccupancyRate = occupancyRate,
            CrowdLevel = crowdLevel,
            RecordedAtUtc = now
        };

        db.OccupancyLogs.Add(log);
        await db.SaveChangesAsync();

        var seatsAvailable = Math.Max(0, capacity - verifiedOccupancy);

        var dto = new BusOccupancyTelemetryDto
        {
            BusId = cleanBusId,
            RegistrationNumber = bus.RegistrationNumber,
            CurrentOccupancy = verifiedOccupancy,
            Capacity = capacity,
            SeatsAvailable = seatsAvailable,
            OccupancyRate = occupancyRate,
            CrowdLevel = crowdLevel,
            TotalInCount = totalIn,
            TotalOutCount = totalOut,
            RecordedAtUtc = now,
            TerminalReset = false
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> GetLatestBusOccupancy(
        string busId,
        IApplicationDbContext db)
    {
        var cleanBusId = busId?.Trim() ?? string.Empty;
        var bus = await db.Buses.FirstOrDefaultAsync(b => b.BusId == cleanBusId);

        if (bus == null)
        {
            return Results.NotFound(new { message = $"Bus with ID '{busId}' was not found." });
        }

        var latestOcc = await db.OccupancyLogs
            .Where(o => o.BusId == cleanBusId)
            .OrderByDescending(o => o.RecordedAtUtc)
            .FirstOrDefaultAsync();

        int capacity = bus.Capacity > 0 ? bus.Capacity : 54;
        int currentOcc = latestOcc?.CurrentOccupancy ?? 0;
        decimal occRate = latestOcc?.OccupancyRate ?? (capacity > 0 ? Math.Round((decimal)currentOcc / capacity * 100m, 1) : 0m);
        string crowdLevel = latestOcc?.CrowdLevel ?? "Low";
        int seatsAvailable = Math.Max(0, capacity - currentOcc);

        var dto = new BusOccupancyTelemetryDto
        {
            BusId = cleanBusId,
            RegistrationNumber = bus.RegistrationNumber,
            CurrentOccupancy = currentOcc,
            Capacity = capacity,
            SeatsAvailable = seatsAvailable,
            OccupancyRate = occRate,
            CrowdLevel = crowdLevel,
            TotalInCount = latestOcc?.InCount ?? 0,
            TotalOutCount = latestOcc?.OutCount ?? 0,
            RecordedAtUtc = latestOcc?.RecordedAtUtc ?? DateTime.UtcNow,
            TerminalReset = false
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> IngestLocationTelemetry(
        string busId,
        [FromBody] BusLocationTelemetryRequest request,
        IApplicationDbContext db)
    {
        var cleanBusId = busId?.Trim() ?? string.Empty;
        var bus = await db.Buses.FirstOrDefaultAsync(b => b.BusId == cleanBusId);

        if (bus == null)
        {
            return Results.NotFound(new { message = $"Bus with ID '{busId}' was not found." });
        }

        var now = request.TimestampUtc ?? DateTime.UtcNow;

        var gps = new GpsLocation
        {
            BusId = cleanBusId,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            SpeedKmh = Math.Max(0m, request.SpeedKmh),
            RecordedAtUtc = now,
            Source = GpsSource.Edge
        };

        db.GpsLocations.Add(gps);
        await db.SaveChangesAsync();

        var dto = new BusLocationTelemetryDto
        {
            BusId = cleanBusId,
            Latitude = gps.Latitude,
            Longitude = gps.Longitude,
            SpeedKmh = gps.SpeedKmh,
            RecordedAtUtc = now
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> ResetBusOccupancy(
        string busId,
        IApplicationDbContext db)
    {
        var cleanBusId = busId?.Trim() ?? string.Empty;
        var bus = await db.Buses.FirstOrDefaultAsync(b => b.BusId == cleanBusId);

        if (bus == null)
        {
            return Results.NotFound(new { message = $"Bus with ID '{busId}' was not found." });
        }

        int capacity = bus.Capacity > 0 ? bus.Capacity : 54;
        var now = DateTime.UtcNow;

        var resetLog = new OccupancyLog
        {
            BusId = cleanBusId,
            InCount = 0,
            OutCount = 0,
            CurrentOccupancy = 0,
            OccupancyRate = 0m,
            CrowdLevel = "Low",
            RecordedAtUtc = now
        };

        db.OccupancyLogs.Add(resetLog);
        await db.SaveChangesAsync();

        var dto = new BusOccupancyTelemetryDto
        {
            BusId = cleanBusId,
            RegistrationNumber = bus.RegistrationNumber,
            CurrentOccupancy = 0,
            Capacity = capacity,
            SeatsAvailable = capacity,
            OccupancyRate = 0m,
            CrowdLevel = "Low",
            TotalInCount = 0,
            TotalOutCount = 0,
            RecordedAtUtc = now,
            TerminalReset = true
        };

        return Results.Ok(dto);
    }

    /// <summary>
    /// Classifies crowd density with a hysteresis margin of 3% to eliminate UI badge flickering.
    /// Under 50%: Low (Seats Available)
    /// 50% - 85%: Moderate (Standing Only)
    /// Over 85%: Crowded (High Load)
    /// </summary>
    public static string ClassifyCrowdLevelWithHysteresis(decimal occupancyRate, string? previousLevel, decimal margin = 3.0m)
    {
        var prev = previousLevel?.Trim() ?? "Low";

        if (prev.Equals("Low", StringComparison.OrdinalIgnoreCase))
        {
            if (occupancyRate >= 85.0m) return "Crowded";
            if (occupancyRate >= 50.0m) return "Moderate";
            return "Low";
        }
        else if (prev.Equals("Moderate", StringComparison.OrdinalIgnoreCase))
        {
            if (occupancyRate < (50.0m - margin)) return "Low";
            if (occupancyRate >= 85.0m) return "Crowded";
            return "Moderate";
        }
        else if (prev.Equals("Crowded", StringComparison.OrdinalIgnoreCase))
        {
            if (occupancyRate < (50.0m - margin)) return "Low";
            if (occupancyRate < (85.0m - margin)) return "Moderate";
            return "Crowded";
        }

        // Default direct classification
        if (occupancyRate < 50.0m) return "Low";
        if (occupancyRate < 85.0m) return "Moderate";
        return "Crowded";
    }
}

