namespace SmartBus.Application.Features.Schedules.DTOs;

public class UpdateScheduleRequest
{
    public string RouteId { get; set; } = string.Empty;
    public string? BusId { get; set; }
    public int? DriverId { get; set; }
    public string DepartureTime { get; set; } = string.Empty;
    public string? ArrivalTime { get; set; }
    public string Direction { get; set; } = "Outbound";
    public string DaysOfWeek { get; set; } = "Daily";
    public string TripType { get; set; } = "Regular";
    public string Status { get; set; } = "Scheduled";
    public bool IsActive { get; set; } = true;
}

