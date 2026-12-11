using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.DriverTrips.DTOs;
using SmartBus.Domain.Entities;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.API.Endpoints;

public static class DriverTripEndpoints
{
    public static IEndpointRouteBuilder MapDriverTripEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/driver/trips")
            .RequireAuthorization("RequireDriverRole")
            .WithTags("Driver Shift & Trips");

        // Get currently active trip for driver
        group.MapGet("/current", GetCurrentActiveTrip)
            .WithName("GetCurrentActiveTrip")
            .WithSummary("Retrieve the driver's currently active shift trip, waypoint progression, and live occupancy");

        // Get driver's scheduled trips
        group.MapGet("/schedule", GetDriverSchedules)
            .WithName("GetDriverSchedules")
            .WithSummary("Retrieve scheduled timetable trips assigned to the driver or their assigned bus");

        // Start a scheduled trip
        group.MapPost("/{scheduleId:int}/start", StartTrip)
            .WithName("StartDriverTrip")
            .WithSummary("Begin an assigned scheduled trip, initialize waypoint progression and live GPS tracking");

        // Advance to next waypoint stop
        group.MapPost("/{scheduleId:int}/advance-stop", AdvanceWaypointStop)
            .WithName("AdvanceWaypointStop")
            .WithSummary("Advance vehicle progression to the next intermediate waypoint stop along the corridor");

        // Record passenger boarding / alighting count (+In / -Out)
        group.MapPost("/{scheduleId:int}/passenger-count", RecordPassengerCount)
            .WithName("RecordPassengerCount")
            .WithSummary("Record passenger boarding and alighting numbers and update live vehicle crowd telemetry");

        // Ingest live GPS coordinates from driver's mobile device
        group.MapPost("/{scheduleId:int}/gps", UpdateDriverGps)
            .WithName("UpdateDriverGps")
            .WithSummary("Record real-time GPS coordinates and speed from driver device");

        // Complete / End trip
        group.MapPost("/{scheduleId:int}/complete", CompleteTrip)
            .WithName("CompleteDriverTrip")
            .WithSummary("Complete active trip, record final arrival time, and log shift completion");

        return app;
    }

    public static async Task<IResult> GetCurrentActiveTrip(ClaimsPrincipal user, IApplicationDbContext db)
    {
        var driverId = GetDriverId(user);
        if (!driverId.HasValue) return Results.Unauthorized();

        var driver = await db.Drivers
            .AsNoTracking()
            .Include(d => d.AssignedBus)
            .FirstOrDefaultAsync(d => d.Id == driverId.Value);

        if (driver is null)
        {
            return Results.NotFound(new { message = "Driver record not found." });
        }

        var activeSchedule = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Route)
                .ThenInclude(r => r!.Stops)
            .Include(s => s.Bus)
            .FirstOrDefaultAsync(s =>
                s.Status == "Active" &&
                (s.DriverId == driver.Id || (driver.AssignedBusId != null && s.BusId == driver.AssignedBusId)));

        if (activeSchedule is null)
        {
            return Results.Ok(new { hasActiveTrip = false, trip = (DriverActiveTripDto?)null });
        }

        var dto = await BuildActiveTripDto(activeSchedule, db);
        return Results.Ok(new { hasActiveTrip = true, trip = dto });
    }

    public static async Task<IResult> GetDriverSchedules(ClaimsPrincipal user, IApplicationDbContext db)
    {
        var driverId = GetDriverId(user);
        if (!driverId.HasValue) return Results.Unauthorized();

        var driver = await db.Drivers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == driverId.Value);

        if (driver is null) return Results.NotFound(new { message = "Driver record not found." });

        var schedules = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Route)
                .ThenInclude(r => r!.Stops)
            .Include(s => s.Bus)
            .Where(s => s.DriverId == driver.Id || (driver.AssignedBusId != null && s.BusId == driver.AssignedBusId))
            .OrderBy(s => s.DepartureTime)
            .ToListAsync();

        var dtos = schedules.Select(s => new DriverTripSummaryDto
        {
            ScheduleId = s.Id,
            RouteId = s.RouteId,
            RouteNumber = s.Route?.RouteNumber ?? string.Empty,
            RouteName = s.Route != null ? $"{s.Route.Origin} ↔ {s.Route.Destination}" : string.Empty,
            Origin = s.Route?.Origin ?? string.Empty,
            Destination = s.Route?.Destination ?? string.Empty,
            Direction = s.Direction,
            DepartureTime = s.DepartureTime.ToString(@"hh\:mm"),
            ArrivalTime = s.ArrivalTime.ToString(@"hh\:mm"),
            TripType = s.TripType,
            Status = s.Status,
            IsAssignedToMe = s.DriverId == driver.Id,
            TotalStopsCount = s.Route?.Stops?.Count ?? 0,
            EstimatedDurationMin = s.Route?.EstimatedDurationMin ?? 0,
            TotalDistanceKm = s.Route?.TotalDistanceKm ?? 0
        }).ToList();

        return Results.Ok(dtos);
    }

    public static async Task<IResult> StartTrip(int scheduleId, ClaimsPrincipal user, IApplicationDbContext db)
    {
        var driverId = GetDriverId(user);
        if (!driverId.HasValue) return Results.Unauthorized();

        var driver = await db.Drivers
            .Include(d => d.AssignedBus)
            .FirstOrDefaultAsync(d => d.Id == driverId.Value);

        if (driver is null) return Results.NotFound(new { message = "Driver not found." });

        var schedule = await db.Schedules
            .Include(s => s.Route)
                .ThenInclude(r => r!.Stops)
            .Include(s => s.Bus)
            .FirstOrDefaultAsync(s => s.Id == scheduleId);

        if (schedule is null)
        {
            return Results.NotFound(new { message = $"Schedule #{scheduleId} not found." });
        }

        // Ensure driver or bus match
        if (schedule.DriverId != driver.Id && schedule.BusId != driver.AssignedBusId)
        {
            return Results.Json(
                new { message = "You are not scheduled for this trip and vehicle." },
                statusCode: StatusCodes.Status403Forbidden);
        }

        // If another trip is already active for this driver, prevent double active
        var existingActive = await db.Schedules
            .FirstOrDefaultAsync(s => s.Id != scheduleId && s.Status == "Active" &&
                (s.DriverId == driver.Id || (driver.AssignedBusId != null && s.BusId == driver.AssignedBusId)));

        if (existingActive != null)
        {
            return Results.Conflict(new
            {
                message = $"You already have an active trip running on Schedule #{existingActive.Id}. Please complete it before starting a new trip."
            });
        }

        var busId = schedule.BusId ?? driver.AssignedBusId;
        if (string.IsNullOrWhiteSpace(busId))
        {
            return Results.BadRequest(new { message = "No transit bus assigned to this schedule or driver." });
        }

        schedule.Status = "Active";
        schedule.CurrentStopSequence = 1;
        schedule.ActualStartTimeUtc = DateTime.UtcNow;
        schedule.ActualEndTimeUtc = null;
        schedule.DriverId = driver.Id;
        schedule.BusId = busId;

        // Seed initial GPS at origin stop if stops exist
        var stops = schedule.Route?.Stops.OrderBy(s => s.SequenceOrder).ToList() ?? new List<Stop>();
        if (stops.Any() && !(await db.GetBusesWithLiveDriverGpsAsync()).Contains(busId))
        {
            var firstStop = stops[0];
            db.GpsLocations.Add(new GpsLocation
            {
                BusId = busId,
                Latitude = firstStop.Latitude,
                Longitude = firstStop.Longitude,
                SpeedKmh = 0m,
                RecordedAtUtc = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();

        var dto = await BuildActiveTripDto(schedule, db);
        return Results.Ok(new
        {
            message = $"Trip started on Route {schedule.Route?.RouteNumber} ({schedule.Route?.Origin} → {schedule.Route?.Destination})",
            trip = dto
        });
    }

    public static async Task<IResult> AdvanceWaypointStop(int scheduleId, ClaimsPrincipal user, IApplicationDbContext db)
    {
        var driverId = GetDriverId(user);
        if (!driverId.HasValue) return Results.Unauthorized();

        var schedule = await db.Schedules
            .Include(s => s.Route)
                .ThenInclude(r => r!.Stops)
            .Include(s => s.Bus)
            .FirstOrDefaultAsync(s => s.Id == scheduleId);

        if (schedule is null) return Results.NotFound(new { message = $"Schedule #{scheduleId} not found." });
        if (schedule.Status != "Active")
        {
            return Results.BadRequest(new { message = "Trip is not currently active." });
        }

        var stops = schedule.Route?.Stops.OrderBy(s => s.SequenceOrder).ToList() ?? new List<Stop>();
        if (!stops.Any())
        {
            return Results.BadRequest(new { message = "Route has no intermediate waypoint stops configured." });
        }

        var maxSeq = stops.Max(s => s.SequenceOrder);
        if (schedule.CurrentStopSequence < maxSeq)
        {
            schedule.CurrentStopSequence++;
        }

        // Post a GPS location at the new stop's coordinates
        var currentStop = stops.FirstOrDefault(s => s.SequenceOrder == schedule.CurrentStopSequence);
        if (currentStop != null && !string.IsNullOrWhiteSpace(schedule.BusId)
            && !(await db.GetBusesWithLiveDriverGpsAsync()).Contains(schedule.BusId))
        {
            db.GpsLocations.Add(new GpsLocation
            {
                BusId = schedule.BusId,
                Latitude = currentStop.Latitude,
                Longitude = currentStop.Longitude,
                SpeedKmh = 0m, // At station
                RecordedAtUtc = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();

        var dto = await BuildActiveTripDto(schedule, db);
        return Results.Ok(new
        {
            message = $"Arrived at waypoint stop: {currentStop?.Name ?? $"Stop #{schedule.CurrentStopSequence}"}",
            trip = dto
        });
    }

    public static async Task<IResult> RecordPassengerCount(
        int scheduleId,
        RecordPassengerCountRequest request,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        if (request is null)
        {
            return Results.BadRequest(new { message = "Invalid passenger count payload." });
        }

        if (request.InCount < 0 || request.OutCount < 0)
        {
            return Results.BadRequest(new { message = "Boarding and alighting counts cannot be negative." });
        }

        var driverId = GetDriverId(user);
        if (!driverId.HasValue) return Results.Unauthorized();

        var schedule = await db.Schedules
            .Include(s => s.Bus)
            .FirstOrDefaultAsync(s => s.Id == scheduleId);

        if (schedule is null) return Results.NotFound(new { message = $"Schedule #{scheduleId} not found." });
        if (string.IsNullOrWhiteSpace(schedule.BusId))
        {
            return Results.BadRequest(new { message = "No bus assigned to this trip." });
        }

        var bus = schedule.Bus ?? await db.Buses.FirstOrDefaultAsync(b => b.BusId == schedule.BusId);
        if (bus is null) return Results.NotFound(new { message = "Assigned bus record not found." });

        // Get previous occupancy
        var lastLog = await db.OccupancyLogs
            .Where(o => o.BusId == bus.BusId)
            .OrderByDescending(o => o.RecordedAtUtc)
            .FirstOrDefaultAsync();

        var previousOcc = lastLog?.CurrentOccupancy ?? 0;
        var newOccupancy = Math.Max(0, previousOcc + request.InCount - request.OutCount);

        // Cap within realistic capacity (up to 125% of seating capacity for peak standing crowd)
        var maxCapacityWithStanding = (int)(bus.Capacity * 1.3f);
        if (newOccupancy > maxCapacityWithStanding)
        {
            newOccupancy = maxCapacityWithStanding;
        }

        var occRate = bus.Capacity > 0 ? Math.Round((decimal)newOccupancy / bus.Capacity * 100, 1) : 0m;
        var crowdLevel = occRate switch
        {
            >= 100m => "Full",
            >= 80m => "High",
            >= 50m => "Medium",
            _ => "Low"
        };

        var now = DateTime.UtcNow;
        var log = new OccupancyLog
        {
            BusId = bus.BusId,
            InCount = request.InCount,
            OutCount = request.OutCount,
            CurrentOccupancy = newOccupancy,
            OccupancyRate = occRate,
            CrowdLevel = crowdLevel,
            RecordedAtUtc = now
        };

        db.OccupancyLogs.Add(log);
        await db.SaveChangesAsync();

        // Calculate total trip boardings
        var tripStartTime = schedule.ActualStartTimeUtc ?? now.AddHours(-1);
        var tripLogs = await db.OccupancyLogs
            .Where(o => o.BusId == bus.BusId && o.RecordedAtUtc >= tripStartTime)
            .ToListAsync();

        var totalBoarded = tripLogs.Sum(l => l.InCount);
        var totalAlighted = tripLogs.Sum(l => l.OutCount);

        var resultDto = new DriverOccupancyResultDto
        {
            BusId = bus.BusId,
            CurrentOccupancy = newOccupancy,
            Capacity = bus.Capacity,
            OccupancyRate = occRate,
            CrowdLevel = crowdLevel,
            LastInCount = request.InCount,
            LastOutCount = request.OutCount,
            TotalBoarded = totalBoarded,
            TotalAlighted = totalAlighted,
            RecordedAtUtc = now
        };

        return Results.Ok(resultDto);
    }

    public static async Task<IResult> UpdateDriverGps(
        int scheduleId,
        DriverGpsUpdateRequest request,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        if (request is null) return Results.BadRequest(new { message = "Invalid GPS coordinates." });

        if (request.Latitude < -90 || request.Latitude > 90 || request.Longitude < -180 || request.Longitude > 180)
        {
            return Results.BadRequest(new { message = "Coordinates out of bounds." });
        }

        var driverId = GetDriverId(user);
        if (!driverId.HasValue) return Results.Unauthorized();

        var driver = await db.Drivers.AsNoTracking().FirstOrDefaultAsync(d => d.Id == driverId.Value);
        if (driver is null) return Results.NotFound(new { message = "Driver not found." });

        var schedule = await db.Schedules.FirstOrDefaultAsync(s => s.Id == scheduleId);
        if (schedule is null || string.IsNullOrWhiteSpace(schedule.BusId))
        {
            return Results.NotFound(new { message = "Active schedule or assigned bus not found." });
        }

        var isAssigned = schedule.DriverId == driver.Id
            || (driver.AssignedBusId != null && schedule.BusId == driver.AssignedBusId);
        if (!isAssigned)
        {
            return Results.Json(
                new { message = "You are not scheduled for this trip and vehicle." },
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (schedule.Status != "Active")
        {
            return Results.Conflict(new { message = "Trip is not currently active." });
        }

        var gps = new GpsLocation
        {
            BusId = schedule.BusId,
            Latitude = Math.Round(request.Latitude, 6),
            Longitude = Math.Round(request.Longitude, 6),
            SpeedKmh = Math.Clamp(Math.Round(request.SpeedKmh, 1), 0m, 200m),
            RecordedAtUtc = DateTime.UtcNow,
            Source = GpsSource.Driver
        };

        db.GpsLocations.Add(gps);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = "GPS telemetry received.", recordedAtUtc = gps.RecordedAtUtc });
    }

    public static async Task<IResult> CompleteTrip(int scheduleId, ClaimsPrincipal user, IApplicationDbContext db)
    {
        var driverId = GetDriverId(user);
        if (!driverId.HasValue) return Results.Unauthorized();

        var schedule = await db.Schedules
            .Include(s => s.Route)
            .Include(s => s.Bus)
            .FirstOrDefaultAsync(s => s.Id == scheduleId);

        if (schedule is null) return Results.NotFound(new { message = $"Schedule #{scheduleId} not found." });
        if (schedule.Status != "Active")
        {
            return Results.BadRequest(new { message = "Trip is not active." });
        }

        var now = DateTime.UtcNow;
        schedule.Status = "Completed";
        schedule.ActualEndTimeUtc = now;

        // Set speed to 0 at trip completion
        if (!string.IsNullOrWhiteSpace(schedule.BusId))
        {
            var lastGps = await db.GpsLocations
                .Where(g => g.BusId == schedule.BusId)
                .OrderByDescending(g => g.RecordedAtUtc)
                .FirstOrDefaultAsync();

            if (lastGps != null)
            {
                db.GpsLocations.Add(new GpsLocation
                {
                    BusId = schedule.BusId,
                    Latitude = lastGps.Latitude,
                    Longitude = lastGps.Longitude,
                    SpeedKmh = 0m,
                    RecordedAtUtc = now
                });
            }
        }

        await db.SaveChangesAsync();

        var durationMin = schedule.ActualStartTimeUtc.HasValue
            ? (int)(now - schedule.ActualStartTimeUtc.Value).TotalMinutes
            : schedule.Route?.EstimatedDurationMin ?? 0;

        return Results.Ok(new
        {
            message = $"Trip on Route {schedule.Route?.RouteNumber} completed successfully.",
            scheduleId = schedule.Id,
            completedAtUtc = now,
            durationMinutes = durationMin
        });
    }

    // Helper utilities
    private static int? GetDriverId(ClaimsPrincipal user)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var driverId))
        {
            return null;
        }
        return driverId;
    }

    private static async Task<DriverActiveTripDto> BuildActiveTripDto(Schedule schedule, IApplicationDbContext db)
    {
        var stops = schedule.Route?.Stops.OrderBy(s => s.SequenceOrder).ToList() ?? new List<Stop>();
        var currentSeq = schedule.CurrentStopSequence;

        var allStopsDto = stops.Select(s => new DriverWaypointStopDto
        {
            StopId = s.StopId,
            Name = s.Name,
            Latitude = s.Latitude,
            Longitude = s.Longitude,
            SequenceOrder = s.SequenceOrder,
            IsCurrent = s.SequenceOrder == currentSeq,
            IsVisited = s.SequenceOrder < currentSeq
        }).ToList();

        var currentStop = stops.FirstOrDefault(s => s.SequenceOrder == currentSeq);
        var nextStop = stops.FirstOrDefault(s => s.SequenceOrder > currentSeq);
        var isTerminal = nextStop == null && stops.Count > 0;

        // Live occupancy
        var busId = schedule.BusId ?? string.Empty;
        var busCapacity = schedule.Bus?.Capacity ?? 54;

        var latestOcc = await db.OccupancyLogs
            .AsNoTracking()
            .Where(o => o.BusId == busId)
            .OrderByDescending(o => o.RecordedAtUtc)
            .FirstOrDefaultAsync();

        var currentOcc = latestOcc?.CurrentOccupancy ?? 0;
        var occRate = latestOcc?.OccupancyRate ?? (busCapacity > 0 ? Math.Round((decimal)currentOcc / busCapacity * 100, 1) : 0m);
        var crowd = latestOcc?.CrowdLevel ?? "Low";

        // Totals since trip start
        var tripStartTime = schedule.ActualStartTimeUtc ?? DateTime.UtcNow.AddHours(-1);
        var tripLogs = await db.OccupancyLogs
            .AsNoTracking()
            .Where(o => o.BusId == busId && o.RecordedAtUtc >= tripStartTime)
            .ToListAsync();

        var totalBoarded = tripLogs.Sum(l => l.InCount);
        var totalAlighted = tripLogs.Sum(l => l.OutCount);

        return new DriverActiveTripDto
        {
            ScheduleId = schedule.Id,
            RouteId = schedule.RouteId,
            RouteNumber = schedule.Route?.RouteNumber ?? string.Empty,
            RouteName = schedule.Route != null ? $"{schedule.Route.Origin} ↔ {schedule.Route.Destination}" : string.Empty,
            Origin = schedule.Route?.Origin ?? string.Empty,
            Destination = schedule.Route?.Destination ?? string.Empty,
            Direction = schedule.Direction,
            BusId = busId,
            BusRegistrationNumber = schedule.Bus?.RegistrationNumber ?? busId,
            BusCapacity = busCapacity,
            DepartureTime = schedule.DepartureTime.ToString(@"hh\:mm"),
            ExpectedArrivalTime = schedule.ArrivalTime.ToString(@"hh\:mm"),
            ActualStartTimeUtc = schedule.ActualStartTimeUtc,
            TripType = schedule.TripType,
            Status = schedule.Status,
            CurrentStopSequence = currentSeq,
            CurrentStopId = currentStop?.StopId,
            CurrentStopName = currentStop?.Name,
            NextStopId = nextStop?.StopId,
            NextStopName = nextStop?.Name,
            IsAtTerminalStop = isTerminal,
            AllStops = allStopsDto,
            CurrentOccupancy = currentOcc,
            OccupancyRate = occRate,
            CrowdLevel = crowd,
            TotalBoarded = totalBoarded,
            TotalAlighted = totalAlighted
        };
    }
}

