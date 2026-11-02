using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Roster.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class DriverAttendanceEndpoints
{
    public static IEndpointRouteBuilder MapDriverAttendanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/driver/attendance")
            .RequireAuthorization("RequireDriverRole")
            .WithTags("Driver Shift Attendance & Cockpit Check-In");

        group.MapGet("/today", GetTodayShift)
            .WithName("GetDriverTodayShift")
            .WithSummary("Get active shift assignment, clock-in status, and hours for authenticated driver");

        group.MapPost("/clock-in", ClockIn)
            .WithName("DriverClockIn")
            .WithSummary("Cockpit mobile check-in to begin operational shift");

        group.MapPost("/clock-out", ClockOut)
            .WithName("DriverClockOut")
            .WithSummary("Cockpit check-out to end shift with automated hours and overtime calculation");

        group.MapGet("/my-roster", GetMyRoster)
            .WithName("GetDriverMyRoster")
            .WithSummary("View personal shift schedule for current and upcoming days");

        return app;
    }

    public static async Task<IResult> GetTodayShift(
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

        var today = DateTime.UtcNow.Date;

        var shift = await db.DriverAttendances
            .Include(a => a.AssignedBus)
            .Include(a => a.AssignedRoute)
            .Where(a => a.DriverId == driverId && a.Date.Date == today)
            .OrderByDescending(a => a.Id)
            .FirstOrDefaultAsync();

        if (shift is null)
        {
            return Results.Ok(new DriverActiveShiftDto
            {
                ShiftId = null,
                DriverId = driver.Id,
                DriverName = driver.FullName,
                Date = today,
                ShiftType = "Unscheduled",
                AssignedBusId = driver.AssignedBusId,
                AssignedBusRegistration = driver.AssignedBus?.RegistrationNumber,
                AssignedRouteId = null,
                AssignedRouteNumber = null,
                AssignedRouteName = null,
                Status = "NoShiftScheduled",
                ClockInAtUtc = null,
                ClockOutAtUtc = null,
                HoursWorkedSoFar = 0m
            });
        }

        decimal? hoursSoFar = null;
        if (shift.ClockInAtUtc.HasValue)
        {
            var endTime = shift.ClockOutAtUtc ?? DateTime.UtcNow;
            hoursSoFar = Math.Round((decimal)(endTime - shift.ClockInAtUtc.Value).TotalHours, 2);
        }

        var activeShiftDto = new DriverActiveShiftDto
        {
            ShiftId = shift.Id,
            DriverId = driver.Id,
            DriverName = driver.FullName,
            Date = shift.Date,
            ShiftType = shift.ShiftType,
            AssignedBusId = shift.AssignedBusId ?? driver.AssignedBusId,
            AssignedBusRegistration = shift.AssignedBus != null ? shift.AssignedBus.RegistrationNumber : driver.AssignedBus?.RegistrationNumber,
            AssignedRouteId = shift.AssignedRouteId,
            AssignedRouteNumber = shift.AssignedRoute != null ? shift.AssignedRoute.RouteNumber : null,
            AssignedRouteName = shift.AssignedRoute != null ? $"{shift.AssignedRoute.Origin} - {shift.AssignedRoute.Destination}" : null,
            Status = shift.Status,
            ClockInAtUtc = shift.ClockInAtUtc,
            ClockOutAtUtc = shift.ClockOutAtUtc,
            HoursWorkedSoFar = hoursSoFar
        };

        return Results.Ok(activeShiftDto);
    }

    public static async Task<IResult> ClockIn(
        [FromBody] DriverClockInRequest? request,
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

        var today = DateTime.UtcNow.Date;

        // Check if there is an active clocked-in shift
        var activeShift = await db.DriverAttendances
            .FirstOrDefaultAsync(a => a.DriverId == driverId && a.Status == "ClockedIn");

        if (activeShift is not null)
        {
            return Results.Conflict(new
            {
                message = "You are already clocked into an active shift.",
                shiftId = activeShift.Id,
                clockInAt = activeShift.ClockInAtUtc
            });
        }

        // Find today's scheduled shift or create an ad-hoc one
        var shift = await db.DriverAttendances
            .FirstOrDefaultAsync(a => a.DriverId == driverId && a.Date.Date == today && a.Status == "Scheduled");

        if (shift is null)
        {
            // Auto-create on-demand shift for driver
            shift = new DriverAttendance
            {
                DriverId = driverId,
                Date = today,
                ShiftType = DateTime.UtcNow.Hour < 14 ? "MorningShift" : "EveningShift",
                AssignedBusId = driver.AssignedBusId,
                Status = "Scheduled",
                AttendanceMethod = request?.AttendanceMethod ?? "MobileCockpit",
                Notes = request?.Notes ?? "Self-initiated mobile check-in",
                CreatedAtUtc = DateTime.UtcNow
            };
            db.DriverAttendances.Add(shift);
        }

        shift.ClockInAtUtc = DateTime.UtcNow;
        shift.Status = "ClockedIn";
        shift.AttendanceMethod = request?.AttendanceMethod ?? shift.AttendanceMethod;
        if (!string.IsNullOrWhiteSpace(request?.Notes))
        {
            shift.Notes = string.IsNullOrWhiteSpace(shift.Notes)
                ? request.Notes
                : $"{shift.Notes} | Check-in: {request.Notes}";
        }

        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = "Successfully clocked in. Have a safe journey!",
            shiftId = shift.Id,
            clockInAtUtc = shift.ClockInAtUtc,
            status = shift.Status,
            shiftType = shift.ShiftType
        });
    }

    public static async Task<IResult> ClockOut(
        [FromBody] DriverClockOutRequest? request,
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        var driverClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(driverClaim, out var driverId))
        {
            return Results.Unauthorized();
        }

        // Find active clocked-in shift
        var shift = await db.DriverAttendances
            .Include(a => a.AssignedBus)
            .Include(a => a.AssignedRoute)
            .Where(a => a.DriverId == driverId && a.Status == "ClockedIn")
            .OrderByDescending(a => a.ClockInAtUtc)
            .FirstOrDefaultAsync();

        if (shift is null)
        {
            return Results.BadRequest(new { message = "No active clocked-in shift found to clock out from." });
        }

        var clockOutTime = DateTime.UtcNow;
        shift.ClockOutAtUtc = clockOutTime;
        shift.Status = "Completed";

        if (shift.ClockInAtUtc.HasValue)
        {
            var totalHours = (decimal)(clockOutTime - shift.ClockInAtUtc.Value).TotalHours;
            shift.TotalHoursWorked = Math.Round(Math.Max(0.01m, totalHours), 2);
            shift.OvertimeHours = Math.Round(Math.Max(0m, shift.TotalHoursWorked.Value - 8.0m), 2);
        }
        else
        {
            shift.TotalHoursWorked = 8.0m;
            shift.OvertimeHours = 0m;
        }

        if (!string.IsNullOrWhiteSpace(request?.Notes))
        {
            shift.Notes = string.IsNullOrWhiteSpace(shift.Notes)
                ? request.Notes
                : $"{shift.Notes} | Check-out: {request.Notes}";
        }

        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = "Shift successfully ended and logged.",
            shiftId = shift.Id,
            clockInAtUtc = shift.ClockInAtUtc,
            clockOutAtUtc = shift.ClockOutAtUtc,
            totalHoursWorked = shift.TotalHoursWorked,
            overtimeHours = shift.OvertimeHours,
            status = shift.Status
        });
    }

    public static async Task<IResult> GetMyRoster(
        IApplicationDbContext db,
        ClaimsPrincipal user)
    {
        var driverClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(driverClaim, out var driverId))
        {
            return Results.Unauthorized();
        }

        var fromDate = DateTime.UtcNow.Date.AddDays(-7);
        var toDate = DateTime.UtcNow.Date.AddDays(14);

        var shifts = await db.DriverAttendances
            .Include(a => a.AssignedBus)
            .Include(a => a.AssignedRoute)
            .Where(a => a.DriverId == driverId && a.Date.Date >= fromDate && a.Date.Date <= toDate)
            .OrderBy(a => a.Date)
            .ThenBy(a => a.ShiftType)
            .Select(a => new DriverAttendanceDto
            {
                Id = a.Id,
                DriverId = a.DriverId,
                DriverName = string.Empty,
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
                CreatedAtUtc = a.CreatedAtUtc
            })
            .ToListAsync();

        return Results.Ok(shifts);
    }
}

