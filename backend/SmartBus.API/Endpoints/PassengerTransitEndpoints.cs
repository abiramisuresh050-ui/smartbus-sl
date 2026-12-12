using SmartBus.Application.Common;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.PassengerTransit;
using SmartBus.Application.Features.PassengerTransit.DTOs;
using SmartBus.Domain.Entities;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.API.Endpoints;

public static class PassengerTransitEndpoints
{
    public static IEndpointRouteBuilder MapPassengerTransitEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/passenger/transit")
            .WithTags("Passenger Transit & Live Tracking");

        // Station / Stop search & autocomplete (optional GPS proximity sorting)
        group.MapGet("/stops", SearchStops)
            .WithName("PassengerSearchStops")
            .WithSummary("Search stations and stops by keyword or find closest transit points via GPS proximity");

        // Route finder / journey planner between Origin and Destination
        group.MapGet("/find-routes", FindRoutes)
            .WithName("PassengerFindRoutes")
            .WithSummary("Find transit corridors between origin and destination stops with dynamic ETAs and crowd telemetry");

        // Live bus telemetry detail for passengers tracking a specific bus
        group.MapGet("/buses/{busId}/live", GetBusLiveTracking)
            .WithName("PassengerGetBusLiveTracking")
            .WithSummary("Retrieve real-time GPS telemetry, crowd status, and stop progression ETA for a specific bus");

        // Live map overlay for an entire route corridor
        group.MapGet("/routes/{routeId}/live-map", GetRouteLiveMap)
            .WithName("PassengerGetRouteLiveMap")
            .WithSummary("Retrieve ordered stops, corridor polyline waypoints, and all active buses on a route");

        // Station live arrival countdown board ("Next buses at Stop X")
        group.MapGet("/stops/{stopId}/arrivals", GetStationArrivals)
            .WithName("PassengerGetStationArrivals")
            .WithSummary("Retrieve live arrivals board and countdown ETAs for upcoming buses at a specific station");

        // Public commuter service disruption alerts & notices
        group.MapGet("/alerts", GetPublicTransitAlerts)
            .WithName("GetPublicTransitAlerts")
            .WithSummary("Retrieve active public transit disruption alerts and road notices");

        // Passenger saved favorite corridors and stations
        group.MapGet("/favorites", GetPassengerFavorites)
            .RequireAuthorization("RequirePassengerRole")
            .WithName("GetPassengerFavorites")
            .WithSummary("Retrieve saved favorite transit routes and stations for the authenticated commuter");

        group.MapPost("/favorites", AddPassengerFavorite)
            .RequireAuthorization("RequirePassengerRole")
            .WithName("AddPassengerFavorite")
            .WithSummary("Save a transit route or station to commuter favorites");

        group.MapDelete("/favorites/{id:int}", DeletePassengerFavorite)
            .RequireAuthorization("RequirePassengerRole")
            .WithName("DeletePassengerFavorite")
            .WithSummary("Remove a saved route or station from commuter favorites");

        return app;
    }

    public static async Task<IResult> SearchStops(
        IApplicationDbContext db,
        [FromQuery] string? search = null,
        [FromQuery] decimal? lat = null,
        [FromQuery] decimal? lng = null,
        [FromQuery] int limit = 30)
    {
        var safeLimit = Math.Clamp(limit, 1, 100);

        var query = db.Stops
            .AsNoTracking()
            .Include(s => s.Route)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(term) ||
                s.StopId.ToLower().Contains(term) ||
                (s.Route != null && (
                    s.Route.RouteNumber.ToLower().Contains(term) ||
                    s.Route.Origin.ToLower().Contains(term) ||
                    s.Route.Destination.ToLower().Contains(term)
                )));
        }

        var stops = await query.Take(150).ToListAsync();

        var dtos = stops.Select(s =>
        {
            double? distMeters = null;
            if (lat.HasValue && lng.HasValue)
            {
                var distKm = PassengerTransitHelpers.CalculateDistanceKm(lat.Value, lng.Value, s.Latitude, s.Longitude);
                distMeters = Math.Round(distKm * 1000.0, 1);
            }

            return new PassengerStopSearchDto
            {
                StopId = s.StopId,
                Name = s.Name,
                Latitude = s.Latitude,
                Longitude = s.Longitude,
                RouteId = s.RouteId,
                RouteNumber = s.Route?.RouteNumber ?? string.Empty,
                RouteName = s.Route != null ? $"{s.Route.Origin} → {s.Route.Destination}" : string.Empty,
                SequenceOrder = s.SequenceOrder,
                DistanceMeters = distMeters
            };
        });

        if (lat.HasValue && lng.HasValue)
        {
            dtos = dtos.OrderBy(d => d.DistanceMeters ?? double.MaxValue);
        }
        else
        {
            dtos = dtos.OrderBy(d => d.Name).ThenBy(d => d.SequenceOrder);
        }

        return Results.Ok(dtos.Take(safeLimit).ToList());
    }

    public static async Task<IResult> FindRoutes(
        IApplicationDbContext db,
        IRouteEtaModel? etaModel = null,
        [FromQuery] string? originStopId = null,
        [FromQuery] string? originQuery = null,
        [FromQuery] string? destinationStopId = null,
        [FromQuery] string? destinationQuery = null,
        [FromQuery] int maxResults = 10)
    {
        if (string.IsNullOrWhiteSpace(originStopId) && string.IsNullOrWhiteSpace(originQuery))
        {
            return Results.BadRequest(new { message = "Origin stop ID or search query is required." });
        }

        if (string.IsNullOrWhiteSpace(destinationStopId) && string.IsNullOrWhiteSpace(destinationQuery))
        {
            return Results.BadRequest(new { message = "Destination stop ID or search query is required." });
        }

        var originClean = (originStopId ?? originQuery)!.Trim().ToLowerInvariant();
        var destClean = (destinationStopId ?? destinationQuery)!.Trim().ToLowerInvariant();

        // Find candidate origin stops
        var originStops = await db.Stops
            .AsNoTracking()
            .Include(s => s.Route)
            .Where(s =>
                s.StopId.ToLower() == originClean ||
                s.Name.ToLower().Contains(originClean))
            .ToListAsync();

        // Find candidate destination stops
        var destStops = await db.Stops
            .AsNoTracking()
            .Include(s => s.Route)
            .Where(s =>
                s.StopId.ToLower() == destClean ||
                s.Name.ToLower().Contains(destClean))
            .ToListAsync();

        if (originStops.Count == 0 || destStops.Count == 0)
        {
            return Results.Ok(new JourneyPlanResponseDto
            {
                OriginQuery = originStopId ?? originQuery ?? string.Empty,
                DestinationQuery = destinationStopId ?? destinationQuery ?? string.Empty,
                FoundRoutesCount = 0,
                Options = new List<JourneyOptionDto>()
            });
        }

        // Pair origin and destination stops sharing the same route corridor where Origin.Sequence < Dest.Sequence
        var candidatePairs = (from orig in originStops
                              from dest in destStops
                              where orig.RouteId == dest.RouteId && orig.SequenceOrder < dest.SequenceOrder
                              select new { Origin = orig, Destination = dest, orig.RouteId })
                              .DistinctBy(p => p.RouteId)
                              .Take(Math.Clamp(maxResults, 1, 20))
                              .ToList();

        if (candidatePairs.Count == 0)
        {
            // Multi-Leg Transfer Search: Connect routeA (origin stop) with routeB (destination stop) via common transfer hub
            var allRoutes = await db.Routes
                .AsNoTracking()
                .Include(r => r.Stops)
                .ToListAsync();

            var transferOptions = new List<JourneyOptionDto>();

            foreach (var orig in originStops)
            {
                var routeA = allRoutes.FirstOrDefault(r => r.RouteId == orig.RouteId);
                if (routeA == null) continue;

                foreach (var dest in destStops)
                {
                    if (orig.RouteId == dest.RouteId) continue;

                    var routeB = allRoutes.FirstOrDefault(r => r.RouteId == dest.RouteId);
                    if (routeB == null) continue;

                    var stopsAAfterOrig = routeA.Stops
                        .Where(s => s.SequenceOrder > orig.SequenceOrder)
                        .OrderBy(s => s.SequenceOrder)
                        .ToList();

                    var stopsBBeforeDest = routeB.Stops
                        .Where(s => s.SequenceOrder < dest.SequenceOrder)
                        .OrderBy(s => s.SequenceOrder)
                        .ToList();

                    foreach (var stopA in stopsAAfterOrig)
                    {
                        var matchingStopB = stopsBBeforeDest.FirstOrDefault(sB =>
                            sB.Name.Equals(stopA.Name, StringComparison.OrdinalIgnoreCase) ||
                            (Math.Abs(sB.Latitude - stopA.Latitude) < 0.008m && Math.Abs(sB.Longitude - stopA.Longitude) < 0.008m));

                        if (matchingStopB != null)
                        {
                            var leg1Span = stopA.SequenceOrder - orig.SequenceOrder;
                            var leg1Dist = Math.Max(1.5m, Math.Round(routeA.TotalDistanceKm * ((decimal)leg1Span / Math.Max(1, routeA.Stops.Count - 1)), 2));
                            var leg1Dur = Math.Max(5, (int)Math.Round(routeA.EstimatedDurationMin * ((double)leg1Span / Math.Max(1, routeA.Stops.Count - 1))));
                            var leg1Fare = PassengerTransitHelpers.CalculateEstimatedFareLkr(leg1Dist);

                            var leg2Span = dest.SequenceOrder - matchingStopB.SequenceOrder;
                            var leg2Dist = Math.Max(1.5m, Math.Round(routeB.TotalDistanceKm * ((decimal)leg2Span / Math.Max(1, routeB.Stops.Count - 1)), 2));
                            var leg2Dur = Math.Max(5, (int)Math.Round(routeB.EstimatedDurationMin * ((double)leg2Span / Math.Max(1, routeB.Stops.Count - 1))));
                            var leg2Fare = PassengerTransitHelpers.CalculateEstimatedFareLkr(leg2Dist);

                            var totalDist = leg1Dist + leg2Dist;
                            var transferWait = 8;
                            var totalDur = leg1Dur + transferWait + leg2Dur;
                            var totalFare = leg1Fare + leg2Fare;

                            transferOptions.Add(new JourneyOptionDto
                            {
                                RouteId = $"{routeA.RouteId}+{routeB.RouteId}",
                                RouteNumber = $"{routeA.RouteNumber} ➔ {routeB.RouteNumber}",
                                RouteName = $"{routeA.Origin} ➔ Transfer at {stopA.Name} ➔ {routeB.Destination}",
                                OriginStop = new JourneyStopItemDto { StopId = orig.StopId, Name = orig.Name, SequenceOrder = orig.SequenceOrder, Latitude = orig.Latitude, Longitude = orig.Longitude },
                                DestinationStop = new JourneyStopItemDto { StopId = dest.StopId, Name = dest.Name, SequenceOrder = dest.SequenceOrder, Latitude = dest.Latitude, Longitude = dest.Longitude },
                                StopsCount = leg1Span + leg2Span,
                                EstimatedDistanceKm = totalDist,
                                EstimatedDurationMin = totalDur,
                                EstimatedFareLkr = totalFare,
                                IsTransferTrip = true,
                                TransferStationName = stopA.Name,
                                TransferWaitMinutes = transferWait,
                                Legs = new List<JourneyLegDto>
                                {
                                    new()
                                    {
                                        LegNumber = 1,
                                        RouteId = routeA.RouteId,
                                        RouteNumber = routeA.RouteNumber,
                                        RouteName = $"{routeA.Origin} → {routeA.Destination}",
                                        BoardingStop = new JourneyStopItemDto { StopId = orig.StopId, Name = orig.Name, SequenceOrder = orig.SequenceOrder, Latitude = orig.Latitude, Longitude = orig.Longitude },
                                        AlightingStop = new JourneyStopItemDto { StopId = stopA.StopId, Name = stopA.Name, SequenceOrder = stopA.SequenceOrder, Latitude = stopA.Latitude, Longitude = stopA.Longitude },
                                        StopsCount = leg1Span,
                                        DistanceKm = leg1Dist,
                                        DurationMin = leg1Dur,
                                        FareLkr = leg1Fare
                                    },
                                    new()
                                    {
                                        LegNumber = 2,
                                        RouteId = routeB.RouteId,
                                        RouteNumber = routeB.RouteNumber,
                                        RouteName = $"{routeB.Origin} → {routeB.Destination}",
                                        BoardingStop = new JourneyStopItemDto { StopId = matchingStopB.StopId, Name = matchingStopB.Name, SequenceOrder = matchingStopB.SequenceOrder, Latitude = matchingStopB.Latitude, Longitude = matchingStopB.Longitude },
                                        AlightingStop = new JourneyStopItemDto { StopId = dest.StopId, Name = dest.Name, SequenceOrder = dest.SequenceOrder, Latitude = dest.Latitude, Longitude = dest.Longitude },
                                        StopsCount = leg2Span,
                                        DistanceKm = leg2Dist,
                                        DurationMin = leg2Dur,
                                        FareLkr = leg2Fare
                                    }
                                }
                            });
                            break;
                        }
                    }
                }
            }

            return Results.Ok(new JourneyPlanResponseDto
            {
                OriginQuery = originStopId ?? originQuery ?? string.Empty,
                DestinationQuery = destinationStopId ?? destinationQuery ?? string.Empty,
                FoundRoutesCount = transferOptions.Count,
                Options = transferOptions
            });
        }

        var routeIds = candidatePairs.Select(p => p.RouteId).Distinct().ToList();

        // Fetch complete routes with all stops
        var routes = await db.Routes
            .AsNoTracking()
            .Include(r => r.Stops)
            .Where(r => routeIds.Contains(r.RouteId))
            .ToDictionaryAsync(r => r.RouteId, r => r);

        // Fetch active schedules on these routes
        var activeSchedules = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Bus)
            .Include(s => s.Driver)
            .Where(s => routeIds.Contains(s.RouteId) && s.Status == "Active")
            .ToListAsync();

        // Fetch scheduled runs for today
        var scheduledRuns = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Bus)
            .Where(s => routeIds.Contains(s.RouteId) && (s.Status == "Scheduled" || s.Status == "Delayed"))
            .OrderBy(s => s.DepartureTime)
            .ToListAsync();

        var activeBusIds = activeSchedules
            .Where(s => !string.IsNullOrEmpty(s.BusId))
            .Select(s => s.BusId!)
            .Distinct()
            .ToList();

        // Latest GPS readings
        var latestGps = await db.GpsLocations
            .AsNoTracking()
            .Where(g => activeBusIds.Contains(g.BusId))
            .GroupBy(g => g.BusId)
            .Select(grp => grp.OrderByDescending(g => g.RecordedAtUtc).First())
            .ToDictionaryAsync(g => g.BusId, g => g);

        // Latest Occupancy readings
        var latestOcc = await db.OccupancyLogs
            .AsNoTracking()
            .Where(o => activeBusIds.Contains(o.BusId))
            .GroupBy(o => o.BusId)
            .Select(grp => grp.OrderByDescending(o => o.RecordedAtUtc).First())
            .ToDictionaryAsync(o => o.BusId, o => o);

        var now = DateTime.UtcNow;
        var options = new List<JourneyOptionDto>();

        foreach (var pair in candidatePairs)
        {
            if (!routes.TryGetValue(pair.RouteId, out var route)) continue;

            var allStopsOrdered = route.Stops.OrderBy(s => s.SequenceOrder).ToList();
            var totalStops = allStopsOrdered.Count;

            var intermediateStops = allStopsOrdered
                .Where(s => s.SequenceOrder >= pair.Origin.SequenceOrder && s.SequenceOrder <= pair.Destination.SequenceOrder)
                .Select(s => new JourneyStopItemDto
                {
                    StopId = s.StopId,
                    Name = s.Name,
                    SequenceOrder = s.SequenceOrder,
                    Latitude = s.Latitude,
                    Longitude = s.Longitude
                })
                .ToList();

            var stopsSpan = pair.Destination.SequenceOrder - pair.Origin.SequenceOrder;
            var spanRatio = totalStops > 1 ? (decimal)stopsSpan / (totalStops - 1) : 1.0m;

            var segmentDistanceKm = Math.Round(route.TotalDistanceKm * spanRatio, 2);
            if (segmentDistanceKm <= 0) segmentDistanceKm = 1.00m;

            var segmentDurationMin = Math.Max(3, (int)Math.Round(route.EstimatedDurationMin * (double)spanRatio));
            var estimatedFare = PassengerTransitHelpers.CalculateEstimatedFareLkr(segmentDistanceKm);

            // Active buses on this route
            var routeActiveSchedules = activeSchedules.Where(s => s.RouteId == pair.RouteId).ToList();
            var activeBusDtos = new List<PassengerActiveBusDto>();

            foreach (var sched in routeActiveSchedules)
            {
                if (string.IsNullOrEmpty(sched.BusId)) continue;
                latestGps.TryGetValue(sched.BusId, out var gps);
                latestOcc.TryGetValue(sched.BusId, out var occ);

                var busSeq = sched.CurrentStopSequence;
                var currentStop = allStopsOrdered.FirstOrDefault(s => s.SequenceOrder == busSeq);

                double? distRemaining = null;
                if (gps != null)
                {
                    distRemaining = PassengerTransitHelpers.CalculateDistanceKm(gps.Latitude, gps.Longitude, pair.Origin.Latitude, pair.Origin.Longitude);
                }

                var (etaMin, etaStatus, etaSource) = PassengerTransitHelpers.CalculateEta(
                    etaModel,
                    route.RouteId,
                    allStopsOrdered,
                    busSeq,
                    pair.Origin.SequenceOrder,
                    totalStops,
                    route.EstimatedDurationMin,
                    gps?.SpeedKmh,
                    distRemaining,
                    gps?.Latitude,
                    gps?.Longitude);

                var remainingStops = Math.Max(0, pair.Origin.SequenceOrder - busSeq);
                var lastPingSeconds = gps != null ? (int?)(now - gps.RecordedAtUtc).TotalSeconds : null;

                activeBusDtos.Add(new PassengerActiveBusDto
                {
                    BusId = sched.BusId,
                    RegistrationNumber = sched.Bus?.RegistrationNumber ?? sched.BusId,
                    Model = sched.Bus?.Model,
                    Capacity = sched.Bus?.Capacity ?? 54,
                    ScheduleId = sched.Id,
                    DriverName = sched.Driver?.FullName,
                    CurrentStopSequence = busSeq,
                    CurrentStopName = currentStop?.Name ?? $"Stop #{busSeq}",
                    Latitude = gps?.Latitude ?? pair.Origin.Latitude,
                    Longitude = gps?.Longitude ?? pair.Origin.Longitude,
                    SpeedKmh = gps?.SpeedKmh ?? 0m,
                    Heading = 0,
                    LastPingAgoSeconds = lastPingSeconds,
                    CurrentOccupancy = occ?.CurrentOccupancy ?? 0,
                    OccupancyRate = occ?.OccupancyRate ?? 0m,
                    CrowdLevel = occ?.CrowdLevel ?? "Low",
                    EtaToOriginMin = etaMin,
                    EtaStatus = etaStatus,
                    EtaSource = etaSource,
                    RemainingStopsToOrigin = remainingStops
                });
            }

            // Scheduled runs on this route
            var routeScheduledRuns = scheduledRuns
                .Where(s => s.RouteId == pair.RouteId)
                .Take(5)
                .Select(s => new PassengerScheduledRunDto
                {
                    ScheduleId = s.Id,
                    DepartureTime = s.DepartureTime,
                    ArrivalTime = s.ArrivalTime,
                    TripType = s.TripType,
                    Status = s.Status,
                    BusRegistration = s.Bus?.RegistrationNumber,
                    BusModel = s.Bus?.Model
                })
                .ToList();

            options.Add(new JourneyOptionDto
            {
                RouteId = route.RouteId,
                RouteNumber = route.RouteNumber,
                RouteName = $"{route.Origin} → {route.Destination}",
                OriginStop = new JourneyStopItemDto
                {
                    StopId = pair.Origin.StopId,
                    Name = pair.Origin.Name,
                    SequenceOrder = pair.Origin.SequenceOrder,
                    Latitude = pair.Origin.Latitude,
                    Longitude = pair.Origin.Longitude
                },
                DestinationStop = new JourneyStopItemDto
                {
                    StopId = pair.Destination.StopId,
                    Name = pair.Destination.Name,
                    SequenceOrder = pair.Destination.SequenceOrder,
                    Latitude = pair.Destination.Latitude,
                    Longitude = pair.Destination.Longitude
                },
                StopsCount = stopsSpan + 1,
                IntermediateStops = intermediateStops,
                EstimatedDistanceKm = segmentDistanceKm,
                EstimatedDurationMin = segmentDurationMin,
                EstimatedFareLkr = estimatedFare,
                IsTransferTrip = false,
                Legs = new List<JourneyLegDto>
                {
                    new()
                    {
                        LegNumber = 1,
                        RouteId = route.RouteId,
                        RouteNumber = route.RouteNumber,
                        RouteName = $"{route.Origin} → {route.Destination}",
                        BoardingStop = new JourneyStopItemDto
                        {
                            StopId = pair.Origin.StopId,
                            Name = pair.Origin.Name,
                            SequenceOrder = pair.Origin.SequenceOrder,
                            Latitude = pair.Origin.Latitude,
                            Longitude = pair.Origin.Longitude
                        },
                        AlightingStop = new JourneyStopItemDto
                        {
                            StopId = pair.Destination.StopId,
                            Name = pair.Destination.Name,
                            SequenceOrder = pair.Destination.SequenceOrder,
                            Latitude = pair.Destination.Latitude,
                            Longitude = pair.Destination.Longitude
                        },
                        StopsCount = stopsSpan + 1,
                        DistanceKm = segmentDistanceKm,
                        DurationMin = segmentDurationMin,
                        FareLkr = estimatedFare,
                        ActiveBuses = activeBusDtos
                    }
                },
                ActiveBuses = activeBusDtos.OrderBy(b => b.EtaToOriginMin ?? int.MaxValue).ToList(),
                NextScheduledRuns = routeScheduledRuns
            });
        }

        var response = new JourneyPlanResponseDto
        {
            OriginQuery = originStopId ?? originQuery ?? string.Empty,
            DestinationQuery = destinationStopId ?? destinationQuery ?? string.Empty,
            FoundRoutesCount = options.Count,
            Options = options.OrderBy(o => o.ActiveBuses.FirstOrDefault()?.EtaToOriginMin ?? int.MaxValue).ToList()
        };

        return Results.Ok(response);
    }

    public static async Task<IResult> GetBusLiveTracking(string busId, IApplicationDbContext db, IRouteEtaModel? etaModel = null)
    {
        var cleanBusId = busId.Trim();

        var bus = await db.Buses
            .AsNoTracking()
            .Include(b => b.CurrentRoute)
                .ThenInclude(r => r!.Stops)
            .Include(b => b.Drivers)
            .FirstOrDefaultAsync(b => b.BusId == cleanBusId);

        if (bus is null)
        {
            return Results.NotFound(new { message = $"Bus '{cleanBusId}' not found." });
        }

        // Active schedule for this bus
        var activeSchedule = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Driver)
            .Include(s => s.Route)
                .ThenInclude(r => r!.Stops)
            .FirstOrDefaultAsync(s => s.BusId == bus.BusId && s.Status == "Active");

        var route = activeSchedule?.Route ?? bus.CurrentRoute;
        var stopsOrdered = route?.Stops.OrderBy(s => s.SequenceOrder).ToList() ?? new List<Stop>();
        var totalStops = stopsOrdered.Count;

        var currentStopSeq = activeSchedule?.CurrentStopSequence ?? 1;

        // Latest GPS
        var latestGps = await db.GpsLocations
            .AsNoTracking()
            .Where(g => g.BusId == cleanBusId)
            .OrderByDescending(g => g.RecordedAtUtc)
            .FirstOrDefaultAsync();

        // Latest Occupancy
        var latestOcc = await db.OccupancyLogs
            .AsNoTracking()
            .Where(o => o.BusId == cleanBusId)
            .OrderByDescending(o => o.RecordedAtUtc)
            .FirstOrDefaultAsync();

        var now = DateTime.UtcNow;
        var currentStop = stopsOrdered.FirstOrDefault(s => s.SequenceOrder == currentStopSeq);
        var nextStop = stopsOrdered.FirstOrDefault(s => s.SequenceOrder == currentStopSeq + 1);

        var progression = new List<PassengerCorridorStopEtaDto>();
        foreach (var stop in stopsOrdered)
        {
            string status;
            int? etaMin = null;
            var etaSource = PassengerTransitHelpers.EtaSourceTimetable;
            double? distFromBusKm = null;

            if (latestGps != null)
            {
                distFromBusKm = Math.Round(PassengerTransitHelpers.CalculateDistanceKm(
                    latestGps.Latitude, latestGps.Longitude, stop.Latitude, stop.Longitude), 2);
            }

            if (stop.SequenceOrder < currentStopSeq)
            {
                status = "Passed";
            }
            else if (stop.SequenceOrder == currentStopSeq)
            {
                status = "Current";
                etaMin = 0;
            }
            else
            {
                status = "Upcoming";
                var (computedEta, _, computedSource) = PassengerTransitHelpers.CalculateEta(
                    etaModel,
                    route?.RouteId ?? string.Empty,
                    stopsOrdered,
                    currentStopSeq,
                    stop.SequenceOrder,
                    totalStops,
                    route?.EstimatedDurationMin ?? 60,
                    latestGps?.SpeedKmh,
                    distFromBusKm,
                    latestGps?.Latitude,
                    latestGps?.Longitude);
                etaMin = computedEta;
                etaSource = computedSource;
            }

            progression.Add(new PassengerCorridorStopEtaDto
            {
                StopId = stop.StopId,
                Name = stop.Name,
                SequenceOrder = stop.SequenceOrder,
                Latitude = stop.Latitude,
                Longitude = stop.Longitude,
                Status = status,
                EstimatedEtaMinutes = etaMin,
                EtaSource = etaSource,
                DistanceFromBusKm = distFromBusKm
            });
        }

        var dto = new PassengerBusLiveDetailDto
        {
            BusId = bus.BusId,
            RegistrationNumber = bus.RegistrationNumber,
            Model = bus.Model,
            Capacity = bus.Capacity,
            ScheduleId = activeSchedule?.Id,
            DriverName = activeSchedule?.Driver?.FullName ?? bus.Drivers.FirstOrDefault()?.FullName,
            RouteId = route?.RouteId ?? string.Empty,
            RouteNumber = route?.RouteNumber ?? string.Empty,
            RouteName = route != null ? $"{route.Origin} → {route.Destination}" : string.Empty,
            Origin = route?.Origin ?? string.Empty,
            Destination = route?.Destination ?? string.Empty,
            Latitude = latestGps?.Latitude ?? stopsOrdered.FirstOrDefault()?.Latitude ?? 6.9271m,
            Longitude = latestGps?.Longitude ?? stopsOrdered.FirstOrDefault()?.Longitude ?? 79.8612m,
            SpeedKmh = latestGps?.SpeedKmh ?? 0m,
            Heading = 0,
            LastPingAgoSeconds = latestGps != null ? (int?)(now - latestGps.RecordedAtUtc).TotalSeconds : null,
            CurrentOccupancy = latestOcc?.CurrentOccupancy ?? 0,
            OccupancyRate = latestOcc?.OccupancyRate ?? 0m,
            CrowdLevel = latestOcc?.CrowdLevel ?? "Low",
            CurrentStopSequence = currentStopSeq,
            CurrentStopName = currentStop?.Name,
            NextStopName = nextStop?.Name,
            StopProgression = progression
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> GetRouteLiveMap(string routeId, IApplicationDbContext db, IRoadPathProvider? roadPaths = null)
    {
        var cleanRouteId = routeId.Trim();

        var route = await db.Routes
            .AsNoTracking()
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.RouteId == cleanRouteId);

        if (route is null)
        {
            return Results.NotFound(new { message = $"Route '{cleanRouteId}' not found." });
        }

        var stopsOrdered = route.Stops
            .OrderBy(s => s.SequenceOrder)
            .Select(s => new JourneyStopItemDto
            {
                StopId = s.StopId,
                Name = s.Name,
                SequenceOrder = s.SequenceOrder,
                Latitude = s.Latitude,
                Longitude = s.Longitude
            })
            .ToList();

        // Get active schedules on this route
        var activeSchedules = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Bus)
            .Include(s => s.Driver)
            .Where(s => s.RouteId == cleanRouteId && s.Status == "Active")
            .ToListAsync();

        var busIds = activeSchedules.Where(s => !string.IsNullOrEmpty(s.BusId)).Select(s => s.BusId!).Distinct().ToList();

        var latestGps = await db.GpsLocations
            .AsNoTracking()
            .Where(g => busIds.Contains(g.BusId))
            .GroupBy(g => g.BusId)
            .Select(grp => grp.OrderByDescending(g => g.RecordedAtUtc).First())
            .ToDictionaryAsync(g => g.BusId, g => g);

        var latestOcc = await db.OccupancyLogs
            .AsNoTracking()
            .Where(o => busIds.Contains(o.BusId))
            .GroupBy(o => o.BusId)
            .Select(grp => grp.OrderByDescending(o => o.RecordedAtUtc).First())
            .ToDictionaryAsync(o => o.BusId, o => o);

        var now = DateTime.UtcNow;
        var activeBuses = activeSchedules.Select(sched =>
        {
            latestGps.TryGetValue(sched.BusId ?? "", out var gps);
            latestOcc.TryGetValue(sched.BusId ?? "", out var occ);

            var currStop = stopsOrdered.FirstOrDefault(s => s.SequenceOrder == sched.CurrentStopSequence);

            return new PassengerActiveBusDto
            {
                BusId = sched.BusId ?? "",
                RegistrationNumber = sched.Bus?.RegistrationNumber ?? sched.BusId ?? "",
                Model = sched.Bus?.Model,
                Capacity = sched.Bus?.Capacity ?? 54,
                ScheduleId = sched.Id,
                DriverName = sched.Driver?.FullName,
                CurrentStopSequence = sched.CurrentStopSequence,
                CurrentStopName = currStop?.Name,
                Latitude = gps?.Latitude ?? currStop?.Latitude ?? 6.9271m,
                Longitude = gps?.Longitude ?? currStop?.Longitude ?? 79.8612m,
                SpeedKmh = gps?.SpeedKmh ?? 0m,
                Heading = 0,
                LastPingAgoSeconds = gps != null ? (int?)(now - gps.RecordedAtUtc).TotalSeconds : null,
                CurrentOccupancy = occ?.CurrentOccupancy ?? 0,
                OccupancyRate = occ?.OccupancyRate ?? 0m,
                CrowdLevel = occ?.CrowdLevel ?? "Low",
                EtaToOriginMin = 0,
                EtaStatus = "EnRoute",
                RemainingStopsToOrigin = 0
            };
        }).ToList();

        var dto = new PassengerCorridorMapDto
        {
            RouteId = route.RouteId,
            RouteNumber = route.RouteNumber,
            RouteName = $"{route.Origin} → {route.Destination}",
            Origin = route.Origin,
            Destination = route.Destination,
            TotalDistanceKm = route.TotalDistanceKm,
            EstimatedDurationMin = route.EstimatedDurationMin,
            Stops = stopsOrdered,
            ActiveBuses = activeBuses
        };

        if (roadPaths is not null)
        {
            var segments = await roadPaths.GetSegmentsAsync(route.Stops.OrderBy(s => s.SequenceOrder).ToList());
            dto.Path = segments.SelectMany(s => s).ToList();
        }

        return Results.Ok(dto);
    }

    public static async Task<IResult> GetStationArrivals(string stopId, IApplicationDbContext db, IRouteEtaModel? etaModel = null)
    {
        var cleanStopId = stopId.Trim();

        var stop = await db.Stops
            .AsNoTracking()
            .Include(s => s.Route)
            .FirstOrDefaultAsync(s => s.StopId == cleanStopId);

        if (stop is null)
        {
            return Results.NotFound(new { message = $"Station/Stop '{cleanStopId}' not found." });
        }

        // Find all stops sharing this station name across all routes (e.g. "Colombo Fort" on 750, 100, 138)
        var stationStops = await db.Stops
            .AsNoTracking()
            .Include(s => s.Route)
            .Where(s => s.Name.ToLower() == stop.Name.ToLower() || s.StopId == cleanStopId)
            .ToListAsync();

        var routeIds = stationStops.Select(s => s.RouteId).Distinct().ToList();

        var routeStops = (await db.Stops
            .AsNoTracking()
            .Where(s => routeIds.Contains(s.RouteId))
            .ToListAsync())
            .GroupBy(s => s.RouteId)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.SequenceOrder).ToList());

        // Find active schedules on these routes
        var activeSchedules = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Bus)
            .Include(s => s.Route)
            .Where(s => routeIds.Contains(s.RouteId) && s.Status == "Active")
            .ToListAsync();

        // Find scheduled departures for today
        var scheduledTrips = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Bus)
            .Include(s => s.Route)
            .Where(s => routeIds.Contains(s.RouteId) && (s.Status == "Scheduled" || s.Status == "Delayed"))
            .OrderBy(s => s.DepartureTime)
            .Take(15)
            .ToListAsync();

        var activeBusIds = activeSchedules.Where(s => !string.IsNullOrEmpty(s.BusId)).Select(s => s.BusId!).Distinct().ToList();

        var latestGps = await db.GpsLocations
            .AsNoTracking()
            .Where(g => activeBusIds.Contains(g.BusId))
            .GroupBy(g => g.BusId)
            .Select(grp => grp.OrderByDescending(g => g.RecordedAtUtc).First())
            .ToDictionaryAsync(g => g.BusId, g => g);

        var latestOcc = await db.OccupancyLogs
            .AsNoTracking()
            .Where(o => activeBusIds.Contains(o.BusId))
            .GroupBy(o => o.BusId)
            .Select(grp => grp.OrderByDescending(o => o.RecordedAtUtc).First())
            .ToDictionaryAsync(o => o.BusId, o => o);

        var arrivals = new List<StationArrivalItemDto>();

        // 1. Process Active Buses
        foreach (var sched in activeSchedules)
        {
            var matchStop = stationStops.FirstOrDefault(s => s.RouteId == sched.RouteId);
            if (matchStop == null) continue;

            routeStops.TryGetValue(sched.RouteId, out var thisRouteStops);
            thisRouteStops ??= new List<Stop>();
            var routeTotalStops = thisRouteStops.Count;
            if (routeTotalStops <= 0) routeTotalStops = 10;
            var busSeq = sched.CurrentStopSequence;

            // Only show if bus hasn't passed this station yet
            if (busSeq > matchStop.SequenceOrder) continue;

            latestGps.TryGetValue(sched.BusId ?? "", out var gps);
            latestOcc.TryGetValue(sched.BusId ?? "", out var occ);

            double? distKm = null;
            if (gps != null)
            {
                distKm = PassengerTransitHelpers.CalculateDistanceKm(gps.Latitude, gps.Longitude, matchStop.Latitude, matchStop.Longitude);
            }

            var (etaMin, etaStatus, etaSource) = PassengerTransitHelpers.CalculateEta(
                etaModel,
                sched.RouteId,
                thisRouteStops,
                busSeq,
                matchStop.SequenceOrder,
                routeTotalStops,
                matchStop.Route?.EstimatedDurationMin ?? 60,
                gps?.SpeedKmh,
                distKm,
                gps?.Latitude,
                gps?.Longitude);

            string etaDisplay = etaMin.HasValue
                ? (etaMin <= 1 ? "Arriving Now" : $"{etaMin} min")
                : "En Route";

            arrivals.Add(new StationArrivalItemDto
            {
                ScheduleId = sched.Id,
                RouteId = sched.RouteId,
                RouteNumber = sched.Route?.RouteNumber ?? string.Empty,
                RouteName = sched.Route != null ? $"{sched.Route.Origin} → {sched.Route.Destination}" : string.Empty,
                Destination = sched.Route?.Destination ?? string.Empty,
                BusId = sched.BusId,
                RegistrationNumber = sched.Bus?.RegistrationNumber ?? sched.BusId,
                BusModel = sched.Bus?.Model,
                Capacity = sched.Bus?.Capacity,
                CurrentOccupancy = occ?.CurrentOccupancy,
                CrowdLevel = occ?.CrowdLevel ?? "Low",
                ScheduledArrivalTime = sched.ArrivalTime,
                EstimatedEtaMinutes = etaMin,
                EtaDisplay = etaDisplay,
                EtaSource = etaSource,
                IsLiveTracked = true,
                Status = etaMin <= 1 ? "Arriving" : "Live"
            });
        }

        // 2. Process Upcoming Scheduled Runs
        foreach (var sched in scheduledTrips)
        {
            // Avoid duplicate if active schedule already listed
            if (arrivals.Any(a => a.ScheduleId == sched.Id)) continue;

            arrivals.Add(new StationArrivalItemDto
            {
                ScheduleId = sched.Id,
                RouteId = sched.RouteId,
                RouteNumber = sched.Route?.RouteNumber ?? string.Empty,
                RouteName = sched.Route != null ? $"{sched.Route.Origin} → {sched.Route.Destination}" : string.Empty,
                Destination = sched.Route?.Destination ?? string.Empty,
                BusId = sched.BusId,
                RegistrationNumber = sched.Bus?.RegistrationNumber,
                BusModel = sched.Bus?.Model,
                Capacity = sched.Bus?.Capacity,
                CurrentOccupancy = null,
                CrowdLevel = "Low",
                ScheduledArrivalTime = sched.ArrivalTime,
                EstimatedEtaMinutes = null,
                EtaDisplay = $"Scheduled at {DateTime.Today.Add(sched.DepartureTime):HH:mm}",
                IsLiveTracked = false,
                Status = sched.Status
            });
        }

        var sortedArrivals = arrivals
            .OrderBy(a => a.EstimatedEtaMinutes ?? int.MaxValue)
            .ThenBy(a => a.ScheduledArrivalTime)
            .ToList();

        var response = new PassengerStationArrivalBoardDto
        {
            StopId = stop.StopId,
            StationName = stop.Name,
            Latitude = stop.Latitude,
            Longitude = stop.Longitude,
            TotalUpcomingBuses = sortedArrivals.Count,
            GeneratedAtUtc = DateTime.UtcNow,
            Arrivals = sortedArrivals
        };

        return Results.Ok(response);
    }

    public static async Task<IResult> GetPassengerFavorites(ClaimsPrincipal user, IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        var favorites = await db.PassengerFavorites
            .AsNoTracking()
            .Include(f => f.Route)
            .Include(f => f.Stop)
            .Where(f => f.PassengerId == passengerId.Value)
            .OrderByDescending(f => f.CreatedAtUtc)
            .ToListAsync();

        var dtos = favorites.Select(f => new PassengerFavoriteDto
        {
            Id = f.Id,
            PassengerId = f.PassengerId,
            Type = f.Type,
            RouteId = f.RouteId,
            RouteNumber = f.Route?.RouteNumber,
            RouteName = f.Route != null ? $"{f.Route.Origin} → {f.Route.Destination}" : null,
            StopId = f.StopId,
            StopName = f.Stop?.Name,
            CustomLabel = f.CustomLabel,
            CreatedAtUtc = f.CreatedAtUtc
        }).ToList();

        return Results.Ok(dtos);
    }

    public static async Task<IResult> AddPassengerFavorite(
        ClaimsPrincipal user,
        CreatePassengerFavoriteRequest request,
        IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        var type = request.Type?.Trim() ?? "Route";
        if (type != "Route" && type != "Stop")
        {
            return Results.BadRequest(new { message = "Favorite type must be 'Route' or 'Stop'." });
        }

        Route? route = null;
        Stop? stop = null;

        if (type == "Route")
        {
            if (string.IsNullOrWhiteSpace(request.RouteId))
            {
                return Results.BadRequest(new { message = "RouteId is required when bookmarking a Route." });
            }

            route = await db.Routes.FirstOrDefaultAsync(r => r.RouteId == request.RouteId.Trim());
            if (route is null)
            {
                return Results.NotFound(new { message = $"Route '{request.RouteId}' not found." });
            }

            // Check if already favorited
            var exists = await db.PassengerFavorites.AnyAsync(f =>
                f.PassengerId == passengerId.Value && f.RouteId == route.RouteId);
            if (exists)
            {
                return Results.Conflict(new { message = "This route is already in your favorites." });
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.StopId))
            {
                return Results.BadRequest(new { message = "StopId is required when bookmarking a Stop/Station." });
            }

            stop = await db.Stops.FirstOrDefaultAsync(s => s.StopId == request.StopId.Trim());
            if (stop is null)
            {
                return Results.NotFound(new { message = $"Station/Stop '{request.StopId}' not found." });
            }

            var exists = await db.PassengerFavorites.AnyAsync(f =>
                f.PassengerId == passengerId.Value && f.StopId == stop.StopId);
            if (exists)
            {
                return Results.Conflict(new { message = "This station is already in your favorites." });
            }
        }

        var favorite = new PassengerFavorite
        {
            PassengerId = passengerId.Value,
            Type = type,
            RouteId = route?.RouteId,
            StopId = stop?.StopId,
            CustomLabel = string.IsNullOrWhiteSpace(request.CustomLabel) ? null : request.CustomLabel.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        await db.PassengerFavorites.AddAsync(favorite);
        await db.SaveChangesAsync();

        var dto = new PassengerFavoriteDto
        {
            Id = favorite.Id,
            PassengerId = favorite.PassengerId,
            Type = favorite.Type,
            RouteId = favorite.RouteId,
            RouteNumber = route?.RouteNumber,
            RouteName = route != null ? $"{route.Origin} → {route.Destination}" : null,
            StopId = favorite.StopId,
            StopName = stop?.Name,
            CustomLabel = favorite.CustomLabel,
            CreatedAtUtc = favorite.CreatedAtUtc
        };

        return Results.Created($"/api/passenger/transit/favorites/{favorite.Id}", dto);
    }

    public static async Task<IResult> DeletePassengerFavorite(int id, ClaimsPrincipal user, IApplicationDbContext db)
    {
        var passengerId = GetPassengerId(user);
        if (!passengerId.HasValue) return Results.Unauthorized();

        var favorite = await db.PassengerFavorites
            .FirstOrDefaultAsync(f => f.Id == id && f.PassengerId == passengerId.Value);

        if (favorite is null)
        {
            return Results.NotFound(new { message = "Favorite not found or not owned by passenger." });
        }

        db.PassengerFavorites.Remove(favorite);
        await db.SaveChangesAsync();

        return Results.NoContent();
    }

    public static async Task<IResult> GetPublicTransitAlerts(
        IApplicationDbContext db,
        [FromQuery] string? routeId = null)
    {
        var query = db.Incidents
            .AsNoTracking()
            .Include(i => i.AffectedRoute)
            .Where(i => i.IsPublicBroadcast && i.Status == "Active");

        if (!string.IsNullOrWhiteSpace(routeId))
        {
            query = query.Where(i => i.AffectedRouteId == routeId.Trim());
        }

        var alerts = await query
            .OrderByDescending(i => i.ReportedAtUtc)
            .Take(20)
            .Select(i => new SmartBus.Application.Features.Incidents.DTOs.PublicTransitAlertDto
            {
                AlertId = i.IncidentId,
                Headline = i.BroadcastHeadline ?? i.Title,
                Description = i.Description,
                IncidentType = i.IncidentType,
                Severity = i.Severity,
                AffectedRouteId = i.AffectedRouteId,
                AffectedRouteNumber = i.AffectedRoute != null ? i.AffectedRoute.RouteNumber : null,
                AffectedRouteName = i.AffectedRoute != null ? $"{i.AffectedRoute.Origin} → {i.AffectedRoute.Destination}" : null,
                ExpectedDelayMinutes = i.ExpectedDelayMinutes,
                ReportedAtUtc = i.ReportedAtUtc
            })
            .ToListAsync();

        return Results.Ok(alerts);
    }

    private static int? GetPassengerId(ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(claim, out var id) ? id : null;
    }
}
