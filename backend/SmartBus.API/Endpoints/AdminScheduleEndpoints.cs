using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Schedules.DTOs;
using SmartBus.Domain.Entities;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.API.Endpoints;

public static class AdminScheduleEndpoints
{
    public static IEndpointRouteBuilder MapAdminScheduleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/schedules")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Schedules");

        // List all scheduled trips with filters
        group.MapGet("/", GetAllSchedules)
            .WithName("GetAllSchedules")
            .WithSummary("Retrieve all transit timetables and shift trip schedules");

        // Options for schedule creation dropdowns (routes, buses, drivers)
        group.MapGet("/options", GetScheduleOptions)
            .WithName("GetScheduleOptions")
            .WithSummary("Retrieve active routes, buses, and drivers for schedule assignment dropdowns");

        // Get single schedule details
        group.MapGet("/{id:int}", GetScheduleById)
            .WithName("GetScheduleById")
            .WithSummary("Retrieve specific schedule trip by identifier");

        // Create new schedule
        group.MapPost("/", CreateSchedule)
            .WithName("CreateSchedule")
            .WithSummary("Create a new timetable trip schedule");

        // Update schedule
        group.MapPut("/{id:int}", UpdateSchedule)
            .WithName("UpdateSchedule")
            .WithSummary("Update timetable schedule details, timings, or assigned vehicle/driver");

        // Patch status
        group.MapPatch("/{id:int}/status", UpdateScheduleStatus)
            .WithName("UpdateScheduleStatus")
            .WithSummary("Update operating status of a scheduled trip (Scheduled, Active, Completed, Cancelled, Delayed)");

        // Delete schedule
        group.MapDelete("/{id:int}", DeleteSchedule)
            .WithName("DeleteSchedule")
            .WithSummary("Delete a timetable trip schedule");

        return app;
    }

    public static async Task<IResult> GetAllSchedules(
        IApplicationDbContext db,
        [FromQuery] string? search = null,
        [FromQuery] string? routeId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? direction = null,
        [FromQuery] bool? isActive = null)
    {
        var query = db.Schedules
            .AsNoTracking()
            .Include(s => s.Route)
            .Include(s => s.Bus)
            .Include(s => s.Driver)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(routeId))
        {
            var cleanRouteId = routeId.Trim();
            query = query.Where(s => s.RouteId == cleanRouteId);
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var cleanStatus = status.Trim().ToLower();
            query = query.Where(s => s.Status.ToLower() == cleanStatus);
        }

        if (!string.IsNullOrWhiteSpace(direction) && !direction.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var cleanDirection = direction.Trim().ToLower();
            query = query.Where(s => s.Direction.ToLower() == cleanDirection);
        }

        if (isActive.HasValue)
        {
            query = query.Where(s => s.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s =>
                (s.Route != null && (
                    s.Route.RouteNumber.ToLower().Contains(term) ||
                    s.Route.Origin.ToLower().Contains(term) ||
                    s.Route.Destination.ToLower().Contains(term))) ||
                (s.Bus != null && (
                    s.Bus.BusId.ToLower().Contains(term) ||
                    s.Bus.RegistrationNumber.ToLower().Contains(term))) ||
                (s.Driver != null && (
                    s.Driver.FullName.ToLower().Contains(term) ||
                    s.Driver.DriverNumber.ToLower().Contains(term))) ||
                s.TripType.ToLower().Contains(term));
        }

        var schedules = await query
            .OrderBy(s => s.DepartureTime)
            .Select(s => new ScheduleDto
            {
                Id = s.Id,
                RouteId = s.RouteId,
                RouteNumber = s.Route != null ? s.Route.RouteNumber : string.Empty,
                RouteName = s.Route != null ? $"{s.Route.Origin} ↔ {s.Route.Destination}" : string.Empty,
                Origin = s.Route != null ? s.Route.Origin : string.Empty,
                Destination = s.Route != null ? s.Route.Destination : string.Empty,
                EstimatedDurationMin = s.Route != null ? s.Route.EstimatedDurationMin : 0,
                TotalDistanceKm = s.Route != null ? s.Route.TotalDistanceKm : 0,
                BusId = s.BusId,
                BusRegistrationNumber = s.Bus != null ? s.Bus.RegistrationNumber : null,
                BusModel = s.Bus != null ? s.Bus.Model : null,
                DriverId = s.DriverId,
                DriverNumber = s.Driver != null ? s.Driver.DriverNumber : null,
                DriverName = s.Driver != null ? s.Driver.FullName : null,
                DepartureTime = s.DepartureTime.ToString(@"hh\:mm"),
                ArrivalTime = s.ArrivalTime.ToString(@"hh\:mm"),
                Direction = s.Direction,
                DaysOfWeek = s.DaysOfWeek,
                TripType = s.TripType,
                Status = s.Status,
                IsActive = s.IsActive,
                CreatedAtUtc = s.CreatedAtUtc
            })
            .ToListAsync();

        return Results.Ok(schedules);
    }

    public static async Task<IResult> GetScheduleOptions(IApplicationDbContext db)
    {
        var routes = await db.Routes
            .AsNoTracking()
            .OrderBy(r => r.RouteNumber)
            .Select(r => new ScheduleRouteOptionDto
            {
                RouteId = r.RouteId,
                RouteNumber = r.RouteNumber,
                Origin = r.Origin,
                Destination = r.Destination,
                EstimatedDurationMin = r.EstimatedDurationMin,
                TotalDistanceKm = r.TotalDistanceKm
            })
            .ToListAsync();

        var buses = await db.Buses
            .AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.RegistrationNumber)
            .Select(b => new ScheduleBusOptionDto
            {
                BusId = b.BusId,
                RegistrationNumber = b.RegistrationNumber,
                Model = b.Model,
                CurrentRouteId = b.CurrentRouteId
            })
            .ToListAsync();

        var drivers = await db.Drivers
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.FullName)
            .Select(d => new ScheduleDriverOptionDto
            {
                DriverId = d.Id,
                DriverNumber = d.DriverNumber,
                FullName = d.FullName,
                AssignedBusId = d.AssignedBusId
            })
            .ToListAsync();

        var options = new ScheduleOptionsDto
        {
            Routes = routes,
            Buses = buses,
            Drivers = drivers
        };

        return Results.Ok(options);
    }

    public static async Task<IResult> GetScheduleById(int id, IApplicationDbContext db)
    {
        if (id <= 0)
        {
            return Results.BadRequest(new { message = "Valid schedule ID is required." });
        }

        var schedule = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Route)
            .Include(s => s.Bus)
            .Include(s => s.Driver)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (schedule is null)
        {
            return Results.NotFound(new { message = $"Schedule #{id} was not found." });
        }

        var dto = new ScheduleDto
        {
            Id = schedule.Id,
            RouteId = schedule.RouteId,
            RouteNumber = schedule.Route?.RouteNumber ?? string.Empty,
            RouteName = schedule.Route != null ? $"{schedule.Route.Origin} ↔ {schedule.Route.Destination}" : string.Empty,
            Origin = schedule.Route?.Origin ?? string.Empty,
            Destination = schedule.Route?.Destination ?? string.Empty,
            EstimatedDurationMin = schedule.Route?.EstimatedDurationMin ?? 0,
            TotalDistanceKm = schedule.Route?.TotalDistanceKm ?? 0,
            BusId = schedule.BusId,
            BusRegistrationNumber = schedule.Bus?.RegistrationNumber,
            BusModel = schedule.Bus?.Model,
            DriverId = schedule.DriverId,
            DriverNumber = schedule.Driver?.DriverNumber,
            DriverName = schedule.Driver?.FullName,
            DepartureTime = schedule.DepartureTime.ToString(@"hh\:mm"),
            ArrivalTime = schedule.ArrivalTime.ToString(@"hh\:mm"),
            Direction = schedule.Direction,
            DaysOfWeek = schedule.DaysOfWeek,
            TripType = schedule.TripType,
            Status = schedule.Status,
            IsActive = schedule.IsActive,
            CreatedAtUtc = schedule.CreatedAtUtc
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> CreateSchedule(CreateScheduleRequest request, IApplicationDbContext db)
    {
        if (request is null)
        {
            return Results.BadRequest(new { message = "Invalid schedule payload." });
        }

        if (string.IsNullOrWhiteSpace(request.RouteId))
        {
            return Results.BadRequest(new { message = "Transit route selection is required." });
        }

        if (string.IsNullOrWhiteSpace(request.DepartureTime))
        {
            return Results.BadRequest(new { message = "Departure time is required (e.g. 06:30)." });
        }

        if (!TryParseTime(request.DepartureTime, out var departureTime))
        {
            return Results.BadRequest(new { message = "Invalid departure time format. Please use 'HH:mm' (e.g. 06:30, 14:15)." });
        }

        var cleanRouteId = request.RouteId.Trim();
        var route = await db.Routes.FirstOrDefaultAsync(r => r.RouteId == cleanRouteId);
        if (route is null)
        {
            return Results.NotFound(new { message = $"Route '{request.RouteId}' was not found." });
        }

        // Determine Arrival Time
        TimeSpan arrivalTime;
        if (!string.IsNullOrWhiteSpace(request.ArrivalTime))
        {
            if (!TryParseTime(request.ArrivalTime, out arrivalTime))
            {
                return Results.BadRequest(new { message = "Invalid arrival time format. Please use 'HH:mm'." });
            }
        }
        else
        {
            // Auto-compute based on route duration
            var durationMinutes = route.EstimatedDurationMin > 0 ? route.EstimatedDurationMin : 60;
            var totalMin = (int)departureTime.TotalMinutes + durationMinutes;
            arrivalTime = TimeSpan.FromMinutes(totalMin % 1440);
        }

        // Validate Bus if provided
        string? busId = null;
        if (!string.IsNullOrWhiteSpace(request.BusId))
        {
            var cleanBusId = request.BusId.Trim();
            var busExists = await db.Buses.AnyAsync(b => b.BusId == cleanBusId);
            if (!busExists)
            {
                return Results.NotFound(new { message = $"Bus '{request.BusId}' was not found in fleet." });
            }
            busId = cleanBusId;
        }

        // Validate Driver if provided
        int? driverId = null;
        if (request.DriverId.HasValue && request.DriverId.Value > 0)
        {
            var driverExists = await db.Drivers.AnyAsync(d => d.Id == request.DriverId.Value);
            if (!driverExists)
            {
                return Results.NotFound(new { message = $"Driver ID #{request.DriverId.Value} was not found." });
            }
            driverId = request.DriverId.Value;
        }

        var direction = NormalizeDirection(request.Direction);
        var tripType = string.IsNullOrWhiteSpace(request.TripType) ? "Regular" : request.TripType.Trim();
        var daysOfWeek = string.IsNullOrWhiteSpace(request.DaysOfWeek) ? "Daily" : request.DaysOfWeek.Trim();

        var schedule = new Schedule
        {
            RouteId = cleanRouteId,
            BusId = busId,
            DriverId = driverId,
            DepartureTime = departureTime,
            ArrivalTime = arrivalTime,
            Direction = direction,
            DaysOfWeek = daysOfWeek,
            TripType = tripType,
            Status = "Scheduled",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Schedules.Add(schedule);
        await db.SaveChangesAsync();

        // Load references for DTO response
        var created = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Route)
            .Include(s => s.Bus)
            .Include(s => s.Driver)
            .FirstAsync(s => s.Id == schedule.Id);

        var responseDto = new ScheduleDto
        {
            Id = created.Id,
            RouteId = created.RouteId,
            RouteNumber = created.Route?.RouteNumber ?? string.Empty,
            RouteName = created.Route != null ? $"{created.Route.Origin} ↔ {created.Route.Destination}" : string.Empty,
            Origin = created.Route?.Origin ?? string.Empty,
            Destination = created.Route?.Destination ?? string.Empty,
            EstimatedDurationMin = created.Route?.EstimatedDurationMin ?? 0,
            TotalDistanceKm = created.Route?.TotalDistanceKm ?? 0,
            BusId = created.BusId,
            BusRegistrationNumber = created.Bus?.RegistrationNumber,
            BusModel = created.Bus?.Model,
            DriverId = created.DriverId,
            DriverNumber = created.Driver?.DriverNumber,
            DriverName = created.Driver?.FullName,
            DepartureTime = created.DepartureTime.ToString(@"hh\:mm"),
            ArrivalTime = created.ArrivalTime.ToString(@"hh\:mm"),
            Direction = created.Direction,
            DaysOfWeek = created.DaysOfWeek,
            TripType = created.TripType,
            Status = created.Status,
            IsActive = created.IsActive,
            CreatedAtUtc = created.CreatedAtUtc
        };

        return Results.Created($"/api/admin/schedules/{schedule.Id}", responseDto);
    }

    public static async Task<IResult> UpdateSchedule(int id, UpdateScheduleRequest request, IApplicationDbContext db)
    {
        if (id <= 0)
        {
            return Results.BadRequest(new { message = "Valid schedule ID is required." });
        }

        if (request is null)
        {
            return Results.BadRequest(new { message = "Invalid schedule payload." });
        }

        if (string.IsNullOrWhiteSpace(request.RouteId))
        {
            return Results.BadRequest(new { message = "Transit route selection is required." });
        }

        if (string.IsNullOrWhiteSpace(request.DepartureTime))
        {
            return Results.BadRequest(new { message = "Departure time is required (e.g. 06:30)." });
        }

        if (!TryParseTime(request.DepartureTime, out var departureTime))
        {
            return Results.BadRequest(new { message = "Invalid departure time format. Please use 'HH:mm'." });
        }

        var schedule = await db.Schedules
            .Include(s => s.Route)
            .Include(s => s.Bus)
            .Include(s => s.Driver)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (schedule is null)
        {
            return Results.NotFound(new { message = $"Schedule #{id} was not found." });
        }

        var cleanRouteId = request.RouteId.Trim();
        var route = await db.Routes.FirstOrDefaultAsync(r => r.RouteId == cleanRouteId);
        if (route is null)
        {
            return Results.NotFound(new { message = $"Route '{request.RouteId}' was not found." });
        }

        TimeSpan arrivalTime;
        if (!string.IsNullOrWhiteSpace(request.ArrivalTime))
        {
            if (!TryParseTime(request.ArrivalTime, out arrivalTime))
            {
                return Results.BadRequest(new { message = "Invalid arrival time format. Please use 'HH:mm'." });
            }
        }
        else
        {
            var durationMinutes = route.EstimatedDurationMin > 0 ? route.EstimatedDurationMin : 60;
            var totalMin = (int)departureTime.TotalMinutes + durationMinutes;
            arrivalTime = TimeSpan.FromMinutes(totalMin % 1440);
        }

        string? busId = null;
        if (!string.IsNullOrWhiteSpace(request.BusId))
        {
            var cleanBusId = request.BusId.Trim();
            var busExists = await db.Buses.AnyAsync(b => b.BusId == cleanBusId);
            if (!busExists)
            {
                return Results.NotFound(new { message = $"Bus '{request.BusId}' was not found in fleet." });
            }
            busId = cleanBusId;
        }

        int? driverId = null;
        if (request.DriverId.HasValue && request.DriverId.Value > 0)
        {
            var driverExists = await db.Drivers.AnyAsync(d => d.Id == request.DriverId.Value);
            if (!driverExists)
            {
                return Results.NotFound(new { message = $"Driver ID #{request.DriverId.Value} was not found." });
            }
            driverId = request.DriverId.Value;
        }

        schedule.RouteId = cleanRouteId;
        schedule.BusId = busId;
        schedule.DriverId = driverId;
        schedule.DepartureTime = departureTime;
        schedule.ArrivalTime = arrivalTime;
        schedule.Direction = NormalizeDirection(request.Direction);
        schedule.DaysOfWeek = string.IsNullOrWhiteSpace(request.DaysOfWeek) ? "Daily" : request.DaysOfWeek.Trim();
        schedule.TripType = string.IsNullOrWhiteSpace(request.TripType) ? "Regular" : request.TripType.Trim();
        schedule.Status = NormalizeStatus(request.Status);
        schedule.IsActive = request.IsActive;
        schedule.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();

        var updated = await db.Schedules
            .AsNoTracking()
            .Include(s => s.Route)
            .Include(s => s.Bus)
            .Include(s => s.Driver)
            .FirstAsync(s => s.Id == id);

        var dto = new ScheduleDto
        {
            Id = updated.Id,
            RouteId = updated.RouteId,
            RouteNumber = updated.Route?.RouteNumber ?? string.Empty,
            RouteName = updated.Route != null ? $"{updated.Route.Origin} ↔ {updated.Route.Destination}" : string.Empty,
            Origin = updated.Route?.Origin ?? string.Empty,
            Destination = updated.Route?.Destination ?? string.Empty,
            EstimatedDurationMin = updated.Route?.EstimatedDurationMin ?? 0,
            TotalDistanceKm = updated.Route?.TotalDistanceKm ?? 0,
            BusId = updated.BusId,
            BusRegistrationNumber = updated.Bus?.RegistrationNumber,
            BusModel = updated.Bus?.Model,
            DriverId = updated.DriverId,
            DriverNumber = updated.Driver?.DriverNumber,
            DriverName = updated.Driver?.FullName,
            DepartureTime = updated.DepartureTime.ToString(@"hh\:mm"),
            ArrivalTime = updated.ArrivalTime.ToString(@"hh\:mm"),
            Direction = updated.Direction,
            DaysOfWeek = updated.DaysOfWeek,
            TripType = updated.TripType,
            Status = updated.Status,
            IsActive = updated.IsActive,
            CreatedAtUtc = updated.CreatedAtUtc
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> UpdateScheduleStatus(int id, UpdateScheduleStatusRequest request, IApplicationDbContext db)
    {
        if (id <= 0)
        {
            return Results.BadRequest(new { message = "Valid schedule ID is required." });
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Status))
        {
            return Results.BadRequest(new { message = "Status value is required." });
        }

        var schedule = await db.Schedules.FirstOrDefaultAsync(s => s.Id == id);
        if (schedule is null)
        {
            return Results.NotFound(new { message = $"Schedule #{id} was not found." });
        }

        schedule.Status = NormalizeStatus(request.Status);
        schedule.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = $"Schedule #{id} status updated to '{schedule.Status}'.",
            id = schedule.Id,
            status = schedule.Status
        });
    }

    public static async Task<IResult> DeleteSchedule(int id, IApplicationDbContext db)
    {
        if (id <= 0)
        {
            return Results.BadRequest(new { message = "Valid schedule ID is required." });
        }

        var schedule = await db.Schedules.FirstOrDefaultAsync(s => s.Id == id);
        if (schedule is null)
        {
            return Results.NotFound(new { message = $"Schedule #{id} was not found." });
        }

        db.Schedules.Remove(schedule);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = $"Schedule #{id} was successfully deleted." });
    }

    // Helper functions
    private static bool TryParseTime(string input, out TimeSpan time)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var clean = input.Trim();
        // Support "06:30", "6:30", "06:30:00"
        if (TimeSpan.TryParse(clean, out time)) return true;

        if (DateTime.TryParse(clean, out var dt))
        {
            time = dt.TimeOfDay;
            return true;
        }

        return false;
    }

    private static string NormalizeDirection(string? direction)
    {
        if (string.IsNullOrWhiteSpace(direction)) return "Outbound";
        var clean = direction.Trim();
        return clean.Equals("Inbound", StringComparison.OrdinalIgnoreCase) ? "Inbound" : "Outbound";
    }

    private static string NormalizeStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return "Scheduled";
        var clean = status.Trim().ToLower();
        return clean switch
        {
            "active" => "Active",
            "completed" => "Completed",
            "cancelled" => "Cancelled",
            "delayed" => "Delayed",
            _ => "Scheduled"
        };
    }
}

