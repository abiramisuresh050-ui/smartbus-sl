namespace SmartBus.Application.Features.Roster.DTOs;

public record DriverAttendanceDto
{
    public long Id { get; init; }
    public int DriverId { get; init; }
    public string DriverName { get; init; } = string.Empty;
    public string DriverContactNumber { get; init; } = string.Empty;
    public string LicenseNumber { get; init; } = string.Empty;
    public DateTime Date { get; init; }
    public string ShiftType { get; init; } = "MorningShift";
    public string? AssignedBusId { get; init; }
    public string? AssignedBusRegistration { get; init; }
    public string? AssignedRouteId { get; init; }
    public string? AssignedRouteNumber { get; init; }
    public string? AssignedRouteName { get; init; }
    public DateTime? ClockInAtUtc { get; init; }
    public DateTime? ClockOutAtUtc { get; init; }
    public decimal? TotalHoursWorked { get; init; }
    public decimal? OvertimeHours { get; init; }
    public string Status { get; init; } = "Scheduled";
    public string AttendanceMethod { get; init; } = "MobileCockpit";
    public string? Notes { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string? ApprovedByAdminId { get; init; }
}

public record AssignShiftRequest
{
    public int DriverId { get; init; }
    public DateTime Date { get; init; }
    public string ShiftType { get; init; } = "MorningShift";
    public string? AssignedBusId { get; init; }
    public string? AssignedRouteId { get; init; }
    public string? Notes { get; init; }
}

public record UpdateShiftRequest
{
    public string? ShiftType { get; init; }
    public string? AssignedBusId { get; init; }
    public string? AssignedRouteId { get; init; }
    public string? Status { get; init; }
    public DateTime? ClockInAtUtc { get; init; }
    public DateTime? ClockOutAtUtc { get; init; }
    public decimal? TotalHoursWorked { get; init; }
    public decimal? OvertimeHours { get; init; }
    public string? Notes { get; init; }
}

public record BulkGenerateRosterRequest
{
    public DateTime StartDate { get; init; }
    public int DaysCount { get; init; } = 7;
    public bool OverwriteExisting { get; init; } = false;
}

public record BulkGenerateRosterResultDto
{
    public int ShiftsCreated { get; init; }
    public int ShiftsSkipped { get; init; }
    public int TotalDriversAssigned { get; init; }
    public string Message { get; init; } = string.Empty;
}

public record RosterStatsDto
{
    public DateTime QueryDate { get; init; }
    public int TotalScheduledToday { get; init; }
    public int CurrentlyClockedIn { get; init; }
    public int CompletedToday { get; init; }
    public int AbsentOrLeaveToday { get; init; }
    public decimal TotalHoursWorkedToday { get; init; }
    public decimal TotalOvertimeHoursToday { get; init; }
    public double ComplianceRatePercent { get; init; }
}

public record DriverClockInRequest
{
    public string? AttendanceMethod { get; init; }
    public string? Notes { get; init; }
}

public record DriverClockOutRequest
{
    public string? Notes { get; init; }
}

public record DriverActiveShiftDto
{
    public long? ShiftId { get; init; }
    public int DriverId { get; init; }
    public string DriverName { get; init; } = string.Empty;
    public DateTime Date { get; init; }
    public string ShiftType { get; init; } = "MorningShift";
    public string? AssignedBusId { get; init; }
    public string? AssignedBusRegistration { get; init; }
    public string? AssignedRouteId { get; init; }
    public string? AssignedRouteNumber { get; init; }
    public string? AssignedRouteName { get; init; }
    public string Status { get; init; } = "Scheduled";
    public DateTime? ClockInAtUtc { get; init; }
    public DateTime? ClockOutAtUtc { get; init; }
    public decimal? HoursWorkedSoFar { get; init; }
    public decimal StandardShiftHours { get; init; } = 8.0m;
}

