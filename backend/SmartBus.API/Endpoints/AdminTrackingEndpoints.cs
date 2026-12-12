using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Tracking.DTOs;
using SmartBus.Domain.Entities;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.API.Endpoints;

public static class AdminTrackingEndpoints
{
    public static IEndpointRouteBuilder MapAdminTrackingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/tracking")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Fleet Tracking");

        // Live telemetry snapshot for all fleet buses
        group.MapGet("/live", GetLiveFleetTelemetry)
            .WithName("GetLiveFleetTelemetry")
            .WithSummary("Retrieve live GPS, speed, and occupancy telemetry for fleet vehicles");

        // Corridor route waypoint coordinates for map lines
        group.MapGet("/corridors", GetCorridorMapOverlays)
            .WithName("GetCorridorMapOverlays")
            .WithSummary("Retrieve route corridor lines and ordered waypoint station coordinates for map overlays");

        // Breadcrumb path history for a specific bus
        group.MapGet("/buses/{busId}/history", GetBusGpsHistory)
            .WithName("GetBusGpsHistory")
            .WithSummary("Retrieve recent GPS breadcrumb trail for route replay");

        // Ingest a live GPS ping
        group.MapPost("/ping", IngestGpsPing)
            .WithName("IngestGpsPing")
            .WithSummary("Ingest a real-time GPS coordinate and speed reading for a transit vehicle");

        // Advance simulation step (for testing & interactive demo)
        group.MapPost("/simulate-step", AdvanceSimulationStep)
            .WithName("AdvanceSimulationStep")
            .WithSummary("Advance simulated fleet movement along route waypoint corridors");

        return app;
    }

    public static async Task<IResult> GetLiveFleetTelemetry(
        IApplicationDbContext db,
        [FromQuery] string? routeId = null,
        [FromQuery] string? search = null)
    {
        var busesQuery = db.Buses
            .AsNoTracking()
            .Include(b => b.CurrentRoute)
            .Include(b => b.Drivers)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(routeId))
        {
            var cleanRouteId = routeId.Trim();
            busesQuery = busesQuery.Where(b => b.CurrentRouteId == cleanRouteId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            busesQuery = busesQuery.Where(b =>
                b.BusId.ToLower().Contains(term) ||
                b.RegistrationNumber.ToLower().Contains(term) ||
                (b.CurrentRoute != null && b.CurrentRoute.RouteNumber.ToLower().Contains(term)));
        }

        var buses = await busesQuery.ToListAsync();
        var busIds = buses.Select(b => b.BusId).ToList();

        // Get latest GPS for each bus
        var latestGpsList = await db.GpsLocations
            .AsNoTracking()
            .Where(g => busIds.Contains(g.BusId))
            .GroupBy(g => g.BusId)
            .Select(grp => grp.OrderByDescending(g => g.RecordedAtUtc).First())
            .ToListAsync();

        var gpsDict = latestGpsList.ToDictionary(g => g.BusId, g => g);

        // Get latest Occupancy for each bus
        var latestOccList = await db.OccupancyLogs
            .AsNoTracking()
            .Where(o => busIds.Contains(o.BusId))
            .GroupBy(o => o.BusId)
            .Select(grp => grp.OrderByDescending(o => o.RecordedAtUtc).First())
            .ToListAsync();

        var occDict = latestOccList.ToDictionary(o => o.BusId, o => o);

        var now = DateTime.UtcNow;
        var telemetry = buses.Select(bus =>
        {
            gpsDict.TryGetValue(bus.BusId, out var gps);
            occDict.TryGetValue(bus.BusId, out var occ);

            var primaryDriver = bus.Drivers.FirstOrDefault(d => d.IsActive) ?? bus.Drivers.FirstOrDefault();

            decimal? lat = gps?.Latitude;
            decimal? lng = gps?.Longitude;
            decimal speed = gps?.SpeedKmh ?? 0m;
            DateTime? lastPing = gps?.RecordedAtUtc;
            int? secondsSincePing = lastPing.HasValue ? (int)(now - lastPing.Value).TotalSeconds : null;

            // Determine status
            string status;
            if (!bus.IsActive)
            {
                status = "Offline";
            }
            else if (!lastPing.HasValue || (secondsSincePing.HasValue && secondsSincePing.Value > 600)) // 10 minutes
            {
                status = "Offline";
            }
            else if (speed > 3.0m)
            {
                status = "Moving";
            }
            else
            {
                status = "Stationary";
            }

            int currentOcc = occ?.CurrentOccupancy ?? 0;
            decimal occRate = occ != null ? occ.OccupancyRate : (bus.Capacity > 0 ? Math.Round((decimal)currentOcc / bus.Capacity * 100, 1) : 0m);
            string crowd = occ?.CrowdLevel ?? "Low";

            return new LiveBusTelemetryDto
            {
                BusId = bus.BusId,
                RegistrationNumber = bus.RegistrationNumber,
                Model = bus.Model,
                Capacity = bus.Capacity,
                IsActive = bus.IsActive,
                CurrentRouteId = bus.CurrentRouteId,
                CurrentRouteNumber = bus.CurrentRoute?.RouteNumber,
                CurrentRouteName = bus.CurrentRoute != null ? $"{bus.CurrentRoute.Origin} ↔ {bus.CurrentRoute.Destination}" : null,
                AssignedDriverId = primaryDriver?.Id,
                AssignedDriverName = primaryDriver?.FullName,
                AssignedDriverNumber = primaryDriver?.DriverNumber,
                AssignedDriverContact = primaryDriver?.ContactNumber,
                Latitude = lat,
                Longitude = lng,
                SpeedKmh = speed,
                LastRecordedAtUtc = lastPing,
                SecondsSinceLastPing = secondsSincePing,
                CurrentOccupancy = currentOcc,
                OccupancyRate = occRate,
                CrowdLevel = crowd,
                TelemetryStatus = status
            };
        }).ToList();

        return Results.Ok(telemetry);
    }

    public static async Task<IResult> GetCorridorMapOverlays(IApplicationDbContext db, IRoadPathProvider? roadPaths = null)
    {
        var routes = await db.Routes
            .AsNoTracking()
            .Include(r => r.Stops)
            .OrderBy(r => r.RouteNumber)
            .ToListAsync();

        var dtos = routes.Select(r => new RouteCorridorMapDto
        {
            RouteId = r.RouteId,
            RouteNumber = r.RouteNumber,
            Origin = r.Origin,
            Destination = r.Destination,
            TotalDistanceKm = r.TotalDistanceKm,
            EstimatedDurationMin = r.EstimatedDurationMin,
            Stops = r.Stops
                .OrderBy(s => s.SequenceOrder)
                .Select(s => new CorridorStopMapDto
                {
                    StopId = s.StopId,
                    Name = s.Name,
                    Latitude = s.Latitude,
                    Longitude = s.Longitude,
                    SequenceOrder = s.SequenceOrder
                })
                .ToList()
        }).ToList();

        if (roadPaths is not null)
        {
            foreach (var (route, dto) in routes.Zip(dtos))
            {
                var segments = await roadPaths.GetSegmentsAsync(route.Stops.OrderBy(s => s.SequenceOrder).ToList());
                dto.Path = segments.SelectMany(s => s).ToList();
            }
        }

        return Results.Ok(dtos);
    }

    public static async Task<IResult> GetBusGpsHistory(string busId, IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(busId))
        {
            return Results.BadRequest(new { message = "Bus identifier is required." });
        }

        var cleanBusId = busId.Trim();
        var history = await db.GpsLocations
            .AsNoTracking()
            .Where(g => g.BusId.ToLower() == cleanBusId.ToLower())
            .OrderByDescending(g => g.RecordedAtUtc)
            .Take(50)
            .Select(g => new BusGpsBreadcrumbDto
            {
                Latitude = g.Latitude,
                Longitude = g.Longitude,
                SpeedKmh = g.SpeedKmh,
                RecordedAtUtc = g.RecordedAtUtc
            })
            .ToListAsync();

        history.Reverse(); // Return in chronological order
        return Results.Ok(history);
    }

    public static async Task<IResult> IngestGpsPing(IngestGpsPingRequest request, IApplicationDbContext db)
    {
        if (request is null)
        {
            return Results.BadRequest(new { message = "Invalid GPS ping payload." });
        }

        if (string.IsNullOrWhiteSpace(request.BusId))
        {
            return Results.BadRequest(new { message = "Bus ID is required." });
        }

        if (request.Latitude < -90 || request.Latitude > 90)
        {
            return Results.BadRequest(new { message = "Latitude must be between -90 and 90." });
        }

        if (request.Longitude < -180 || request.Longitude > 180)
        {
            return Results.BadRequest(new { message = "Longitude must be between -180 and 180." });
        }

        var cleanBusId = request.BusId.Trim();
        var bus = await db.Buses
            .Include(b => b.CurrentRoute)
            .Include(b => b.Drivers)
            .FirstOrDefaultAsync(b => b.BusId.ToLower() == cleanBusId.ToLower());

        if (bus is null)
        {
            return Results.NotFound(new { message = $"Bus '{request.BusId}' was not found in fleet." });
        }

        var now = DateTime.UtcNow;
        var gps = new GpsLocation
        {
            BusId = bus.BusId,
            Latitude = Math.Round(request.Latitude, 6),
            Longitude = Math.Round(request.Longitude, 6),
            SpeedKmh = Math.Max(0, Math.Round(request.SpeedKmh, 1)),
            RecordedAtUtc = now
        };

        db.GpsLocations.Add(gps);

        // Update occupancy if provided
        int currentOcc = 0;
        decimal occRate = 0m;
        string crowd = "Low";

        if (request.CurrentOccupancy.HasValue)
        {
            currentOcc = Math.Max(0, request.CurrentOccupancy.Value);
            occRate = bus.Capacity > 0 ? Math.Round((decimal)currentOcc / bus.Capacity * 100, 1) : 0m;
            var previousLevel = await db.OccupancyLogs
                .Where(o => o.BusId == bus.BusId)
                .OrderByDescending(o => o.RecordedAtUtc)
                .Select(o => o.CrowdLevel)
                .FirstOrDefaultAsync();
            crowd = CrowdLevels.Classify(occRate, previousLevel);

            var occLog = new OccupancyLog
            {
                BusId = bus.BusId,
                CurrentOccupancy = currentOcc,
                OccupancyRate = occRate,
                CrowdLevel = crowd,
                RecordedAtUtc = now
            };

            db.OccupancyLogs.Add(occLog);
        }

        await db.SaveChangesAsync();

        var primaryDriver = bus.Drivers.FirstOrDefault(d => d.IsActive) ?? bus.Drivers.FirstOrDefault();
        var dto = new LiveBusTelemetryDto
        {
            BusId = bus.BusId,
            RegistrationNumber = bus.RegistrationNumber,
            Model = bus.Model,
            Capacity = bus.Capacity,
            IsActive = bus.IsActive,
            CurrentRouteId = bus.CurrentRouteId,
            CurrentRouteNumber = bus.CurrentRoute?.RouteNumber,
            CurrentRouteName = bus.CurrentRoute != null ? $"{bus.CurrentRoute.Origin} ↔ {bus.CurrentRoute.Destination}" : null,
            AssignedDriverId = primaryDriver?.Id,
            AssignedDriverName = primaryDriver?.FullName,
            AssignedDriverNumber = primaryDriver?.DriverNumber,
            AssignedDriverContact = primaryDriver?.ContactNumber,
            Latitude = gps.Latitude,
            Longitude = gps.Longitude,
            SpeedKmh = gps.SpeedKmh,
            LastRecordedAtUtc = gps.RecordedAtUtc,
            SecondsSinceLastPing = 0,
            CurrentOccupancy = currentOcc,
            OccupancyRate = occRate,
            CrowdLevel = crowd,
            TelemetryStatus = gps.SpeedKmh > 3.0m ? "Moving" : "Stationary"
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> AdvanceSimulationStep(IApplicationDbContext db)
    {
        var activeBuses = await db.Buses
            .Include(b => b.CurrentRoute)
                .ThenInclude(r => r!.Stops)
            .Where(b => b.IsActive && b.CurrentRouteId != null && b.CurrentRoute!.Stops.Any())
            .ToListAsync();

        if (!activeBuses.Any())
        {
            return Results.Ok(new { message = "No active fleet buses assigned to routes with waypoints.", updatedCount = 0 });
        }

        var now = DateTime.UtcNow;
        var rnd = new Random();
        var updatedCount = 0;
        var driverTracked = await db.GetBusesWithLiveDriverGpsAsync();

        foreach (var bus in activeBuses)
        {
            if (driverTracked.Contains(bus.BusId)) continue;

            var stops = bus.CurrentRoute!.Stops.OrderBy(s => s.SequenceOrder).ToList();
            if (stops.Count == 0) continue;

            // Get last location
            var lastGps = await db.GpsLocations
                .Where(g => g.BusId == bus.BusId)
                .OrderByDescending(g => g.RecordedAtUtc)
                .FirstOrDefaultAsync();

            decimal nextLat, nextLng;
            decimal nextSpeed = rnd.Next(25, 52); // Realistic city speed 25-50 km/h

            if (lastGps == null)
            {
                // Start at origin stop with minor jitter
                nextLat = stops[0].Latitude + (decimal)(rnd.NextDouble() * 0.0006 - 0.0003);
                nextLng = stops[0].Longitude + (decimal)(rnd.NextDouble() * 0.0006 - 0.0003);
            }
            else
            {
                // Advance towards nearest or next stop
                // Simple interpolation step along stops sequence
                var closestStopIdx = 0;
                double minDistance = double.MaxValue;
                for (int i = 0; i < stops.Count; i++)
                {
                    double dLat = (double)(stops[i].Latitude - lastGps.Latitude);
                    double dLng = (double)(stops[i].Longitude - lastGps.Longitude);
                    double dist = dLat * dLat + dLng * dLng;
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        closestStopIdx = i;
                    }
                }

                int targetStopIdx = (closestStopIdx + 1) % stops.Count;
                var targetStop = stops[targetStopIdx];

                // Interpolate 15% towards target stop
                decimal stepRatio = 0.18m;
                nextLat = lastGps.Latitude + (targetStop.Latitude - lastGps.Latitude) * stepRatio;
                nextLng = lastGps.Longitude + (targetStop.Longitude - lastGps.Longitude) * stepRatio;
            }

            var gps = new GpsLocation
            {
                BusId = bus.BusId,
                Latitude = Math.Round(nextLat, 6),
                Longitude = Math.Round(nextLng, 6),
                SpeedKmh = nextSpeed,
                RecordedAtUtc = now,
                Source = GpsSource.Simulator
            };
            db.GpsLocations.Add(gps);

            // Random realistic occupancy
            int occ = rnd.Next(12, Math.Max(15, bus.Capacity - 5));
            decimal occRate = Math.Round((decimal)occ / bus.Capacity * 100, 1);
            var previousLevel = await db.OccupancyLogs
                .Where(o => o.BusId == bus.BusId)
                .OrderByDescending(o => o.RecordedAtUtc)
                .Select(o => o.CrowdLevel)
                .FirstOrDefaultAsync();
            string crowd = CrowdLevels.Classify(occRate, previousLevel);

            var occLog = new OccupancyLog
            {
                BusId = bus.BusId,
                CurrentOccupancy = occ,
                OccupancyRate = occRate,
                CrowdLevel = crowd,
                RecordedAtUtc = now
            };
            db.OccupancyLogs.Add(occLog);
            updatedCount++;
        }

        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = $"Simulation advanced {updatedCount} active fleet buses with live GPS & telemetry.",
            updatedCount,
            timestampUtc = now
        });
    }
}

