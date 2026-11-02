using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Roster.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class AdminRosterEndpoints
{
    public static IEndpointRouteBuilder MapAdminRosterEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/roster")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Driver Shift & Roster Management");

        group.MapGet("/", GetRoster)
            .WithName("GetAdminRoster")
            .WithSummary("List driver shift assignments and attendance records with filtering");

        group.MapGet("/stats", GetRosterStats)
            .WithName("GetAdminRosterStats")
            .WithSummary("Get daily roster KPI statistics and shift compliance overview");

        group.MapGet("/{id:long}", GetShiftById)
            .WithName("GetAdminShiftById")
            .WithSummary("Get specific shift attendance record by id");

        group.MapPost("/assign", AssignShift)
            .WithName("AssignAdminShift")
            .WithSummary("Assign a driver to a shift, bus, and route for a specific date");

        group.MapPut("/{id:long}", UpdateShift)
            .WithName("UpdateAdminShift")
            .WithSummary("Update shift details, status, or manual attendance timestamps");

        group.MapDelete("/{id:long}", DeleteShift)
            .WithName("DeleteAdminShift")
            .WithSummary("Delete a scheduled shift assignment");

        group.MapPost("/bulk-generate", BulkGenerateRoster)
            .WithName("BulkGenerateAdminRoster")
            .WithSummary("Auto-generate weekly roster assignments across active fleet and routes");

        return app;
    }

    public static async Task<IResult> GetRoster(
        [FromQuery] DateTime? date,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] int? driverId,
        [FromQuery] string? status,
        [FromQuery] string? shiftType,
        IApplicationDbContext db)
    {
        var query = db.DriverAttendances
            .Include(a => a.Driver)
            .Include(a => a.AssignedBus)
            .Include(a => a.AssignedRoute)
            .AsNoTracking()
            .AsQueryable();

        if (date.HasValue)
        {
            var targetDate = date.Value.Date;
            query = query.Where(a => a.Date.Date == targetDate);
        }
        else
        {
            if (startDate.HasValue)
            {
                var sDate = startDate.Value.Date;
                query = query.Where(a => a.Date.Date >= sDate);
            }
            if (endDate.HasValue)
            {
                var eDate = endDate.Value.Date;
                query = query.Where(a => a.Date.Date <= eDate);
            }
        }

        if (driverId.HasValue)
        {
            query = query.Where(a => a.DriverId == driverId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(a => a.Status.ToLower() == status.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(shiftType))
        {
            query = query.Where(a => a.ShiftType.ToLower() == shiftType.ToLower());
        }

        var list = await query
            .OrderByDescending(a => a.Date)
            .ThenBy(a => a.ShiftType)
            .ThenBy(a => a.Driver != null ? a.Driver.FullName : string.Empty)
            .Select(a => new DriverAttendanceDto
            {
                Id = a.Id,
                DriverId = a.DriverId,
                DriverName = a.Driver != null ? a.Driver.FullName : "Unknown",
                DriverContactNumber = a.Driver != null ? a.Driver.ContactNumber : string.Empty,
                LicenseNumber = a.Driver != null ? a.Driver.LicenseNumber : string.Empty,
                Date = a.Date,
                ShiftType = a.ShiftType,
                AssignedBusId = a.AssignedBusId,
                AssignedBusRegistration = a.AssignedBus != null ? a.AssignedBus.RegistrationNumber : null,
                AssignedRouteId = a.AssignedRouteId,
                AssignedRouteNumber = a.AssignedRoute != null ? a.AssignedRoute.RouteNumber : null,
                AssignedRouteName = a.AssignedRoute != null ? $"{a.AssignedRoute.Origin} - {a.AssignedRoute.Destination}" : null,
                ClockInAtUtc = a.ClockInAtUtc,
                ClockOutAtUtc = a.ClockOutAtUtc,
                TotalHoursWorked = a.TotalHoursWorked,
                OvertimeHours = a.OvertimeHours,
                Status = a.Status,
                AttendanceMethod = a.AttendanceMethod,
                Notes = a.Notes,
                CreatedAtUtc = a.CreatedAtUtc,
                ApprovedByAdminId = a.ApprovedByAdminId
            })
            .ToListAsync();

        return Results.Ok(list);
    }

    public static async Task<IResult> GetRosterStats(
        [FromQuery] DateTime? date,
        IApplicationDbContext db)
    {
        var targetDate = (date ?? DateTime.UtcNow).Date;

        var attendances = await db.DriverAttendances
            .Where(a => a.Date.Date == targetDate)
            .ToListAsync();

        var totalScheduled = attendances.Count;
        var clockedIn = attendances.Count(a => a.Status == "ClockedIn");
        var completed = attendances.Count(a => a.Status == "Completed");
        var absentOrLeave = attendances.Count(a => a.Status is "Absent" or "OnLeave");
        var totalHours = attendances.Sum(a => a.TotalHoursWorked ?? 0m);
        var totalOvertime = attendances.Sum(a => a.OvertimeHours ?? 0m);

        var activeOrCompleted = clockedIn + completed;
        var complianceRate = totalScheduled > 0
            ? Math.Round((double)activeOrCompleted / totalScheduled * 100.0, 1)
            : 100.0;

        var stats = new RosterStatsDto
        {
            QueryDate = targetDate,
            TotalScheduledToday = totalScheduled,
            CurrentlyClockedIn = clockedIn,
            CompletedToday = completed,
            AbsentOrLeaveToday = absentOrLeave,
            TotalHoursWorkedToday = totalHours,
            TotalOvertimeHoursToday = totalOvertime,
            ComplianceRatePercent = complianceRate
        };

        return Results.Ok(stats);
    }

    public static async Task<IResult> GetShiftById(
        long id,
        IApplicationDbContext db)
    {
        var item = await db.DriverAttendances
            .Include(a => a.Driver)
            .Include(a => a.AssignedBus)
            .Include(a => a.AssignedRoute)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (item is null)
        {
            return Results.NotFound(new { message = $"Shift attendance record {id} not found." });
        }

        var dto = new DriverAttendanceDto
        {
            Id = item.Id,
            DriverId = item.DriverId,
            DriverName = item.Driver != null ? item.Driver.FullName : "Unknown",
            DriverContactNumber = item.Driver != null ? item.Driver.ContactNumber : string.Empty,
            LicenseNumber = item.Driver != null ? item.Driver.LicenseNumber : string.Empty,
            Date = item.Date,
            ShiftType = item.ShiftType,
            AssignedBusId = item.AssignedBusId,
            AssignedBusRegistration = item.AssignedBus != null ? item.AssignedBus.RegistrationNumber : null,
            AssignedRouteId = item.AssignedRouteId,
            AssignedRouteNumber = item.AssignedRoute != null ? item.AssignedRoute.RouteNumber : null,
            AssignedRouteName = item.AssignedRoute != null ? $"{item.AssignedRoute.Origin} - {item.AssignedRoute.Destination}" : null,
            ClockInAtUtc = item.ClockInAtUtc,
            ClockOutAtUtc = item.ClockOutAtUtc,
            TotalHoursWorked = item.TotalHoursWorked,
            OvertimeHours = item.OvertimeHours,
            Status = item.Status,
            AttendanceMethod = item.AttendanceMethod,
            Notes = item.Notes,
            CreatedAtUtc = item.CreatedAtUtc,
            ApprovedByAdminId = item.ApprovedByAdminId
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> AssignShift(
        [FromBody] AssignShiftRequest request,
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        if (request.DriverId <= 0)
        {
            return Results.BadRequest(new { message = "Valid Driver ID is required." });
        }

        var driverExists = await db.Drivers.AnyAsync(d => d.Id == request.DriverId);
        if (!driverExists)
        {
            return Results.NotFound(new { message = $"Driver with ID {request.DriverId} does not exist." });
        }

        var targetDate = request.Date.Date;
        var existingShift = await db.DriverAttendances
            .FirstOrDefaultAsync(a => a.DriverId == request.DriverId && a.Date.Date == targetDate);

        if (existingShift is not null)
        {
            return Results.Conflict(new
            {
                message = $"Driver already has a {existingShift.ShiftType} shift scheduled on {targetDate:yyyy-MM-dd} (Status: {existingShift.Status})."
            });
        }

        var adminId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "Admin";

        var attendance = new DriverAttendance
        {
            DriverId = request.DriverId,
            Date = targetDate,
            ShiftType = string.IsNullOrWhiteSpace(request.ShiftType) ? "MorningShift" : request.ShiftType,
            AssignedBusId = request.AssignedBusId,
            AssignedRouteId = request.AssignedRouteId,
            Status = "Scheduled",
            AttendanceMethod = "MobileCockpit",
            Notes = request.Notes,
            CreatedAtUtc = DateTime.UtcNow,
            ApprovedByAdminId = adminId
        };

        db.DriverAttendances.Add(attendance);
        await db.SaveChangesAsync();

        return Results.Created($"/api/admin/roster/{attendance.Id}", new
        {
            message = "Driver shift successfully assigned.",
            shiftId = attendance.Id
        });
    }

    public static async Task<IResult> UpdateShift(
        long id,
        [FromBody] UpdateShiftRequest request,
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        var shift = await db.DriverAttendances.FirstOrDefaultAsync(a => a.Id == id);
        if (shift is null)
        {
            return Results.NotFound(new { message = $"Shift attendance record {id} not found." });
        }

        if (!string.IsNullOrWhiteSpace(request.ShiftType))
        {
            shift.ShiftType = request.ShiftType;
        }

        if (request.AssignedBusId != null)
        {
            shift.AssignedBusId = request.AssignedBusId;
        }

        if (request.AssignedRouteId != null)
        {
            shift.AssignedRouteId = request.AssignedRouteId;
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            shift.Status = request.Status;
        }

        if (request.ClockInAtUtc.HasValue)
        {
            shift.ClockInAtUtc = request.ClockInAtUtc.Value;
        }

        if (request.ClockOutAtUtc.HasValue)
        {
            shift.ClockOutAtUtc = request.ClockOutAtUtc.Value;
        }

        if (request.TotalHoursWorked.HasValue)
        {
            shift.TotalHoursWorked = request.TotalHoursWorked.Value;
        }
        else if (shift.ClockInAtUtc.HasValue && shift.ClockOutAtUtc.HasValue)
        {
            var diffHours = (decimal)(shift.ClockOutAtUtc.Value - shift.ClockInAtUtc.Value).TotalHours;
            shift.TotalHoursWorked = Math.Round(Math.Max(0m, diffHours), 2);
            shift.OvertimeHours = Math.Round(Math.Max(0m, (shift.TotalHoursWorked.Value - 8.0m)), 2);
        }

        if (request.OvertimeHours.HasValue)
        {
            shift.OvertimeHours = request.OvertimeHours.Value;
        }

        if (request.Notes != null)
        {
            shift.Notes = request.Notes;
        }

        shift.ApprovedByAdminId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? shift.ApprovedByAdminId;

        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = "Shift attendance updated successfully.",
            shiftId = shift.Id,
            status = shift.Status,
            totalHours = shift.TotalHoursWorked
        });
    }

    public static async Task<IResult> DeleteShift(
        long id,
        IApplicationDbContext db)
    {
        var shift = await db.DriverAttendances.FirstOrDefaultAsync(a => a.Id == id);
        if (shift is null)
        {
            return Results.NotFound(new { message = $"Shift record {id} not found." });
        }

        if (shift.Status == "ClockedIn")
        {
            return Results.BadRequest(new { message = "Cannot delete a shift while the driver is currently clocked in." });
        }

        db.DriverAttendances.Remove(shift);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = $"Shift assignment {id} deleted successfully." });
    }

    public static async Task<IResult> BulkGenerateRoster(
        [FromBody] BulkGenerateRosterRequest request,
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        var days = Math.Clamp(request.DaysCount, 1, 14);
        var startDate = request.StartDate.Date == default ? DateTime.UtcNow.Date : request.StartDate.Date;
        var adminId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "Admin";

        var drivers = await db.Drivers.Where(d => d.IsActive).ToListAsync();
        if (drivers.Count == 0)
        {
            return Results.BadRequest(new { message = "No active drivers found to assign shifts." });
        }

        var buses = await db.Buses.Where(b => b.IsActive).ToListAsync();
        var routes = await db.Routes.ToListAsync();

        var createdCount = 0;
        var skippedCount = 0;

        for (int day = 0; day < days; day++)
        {
            var currentDate = startDate.AddDays(day);

            for (int i = 0; i < drivers.Count; i++)
            {
                var driver = drivers[i];
                // Alternate morning and evening shifts based on day + driver index
                var shiftType = (day + i) % 2 == 0 ? "MorningShift" : "EveningShift";

                var existing = await db.DriverAttendances
                    .AnyAsync(a => a.DriverId == driver.Id && a.Date.Date == currentDate);

                if (existing)
                {
                    if (!request.OverwriteExisting)
                    {
                        skippedCount++;
                        continue;
                    }
                }

                var assignedBus = buses.Count > 0 ? buses[i % buses.Count] : null;
                var assignedRoute = routes.Count > 0 ? routes[i % routes.Count] : null;

                var attendance = new DriverAttendance
                {
                    DriverId = driver.Id,
                    Date = currentDate,
                    ShiftType = shiftType,
                    AssignedBusId = assignedBus?.BusId,
                    AssignedRouteId = assignedRoute?.RouteId,
                    Status = "Scheduled",
                    AttendanceMethod = "MobileCockpit",
                    Notes = $"Auto-generated regular shift ({shiftType})",
                    CreatedAtUtc = DateTime.UtcNow,
                    ApprovedByAdminId = adminId
                };

                db.DriverAttendances.Add(attendance);
                createdCount++;
            }
        }

        await db.SaveChangesAsync();

        var result = new BulkGenerateRosterResultDto
        {
            ShiftsCreated = createdCount,
            ShiftsSkipped = skippedCount,
            TotalDriversAssigned = drivers.Count,
            Message = $"Generated {createdCount} shift assignments across {days} days ({skippedCount} existing shifts preserved)."
        };

        return Results.Ok(result);
    }
}

