namespace SmartBus.Application.Features.Schedules.DTOs;

public class CreateScheduleRequest
{
    public string RouteId { get; set; } = string.Empty;
    public string? BusId { get; set; }
    public int? DriverId { get; set; }
    public string DepartureTime { get; set; } = string.Empty; // e.g. "06:30" or "06:30:00"
    public string? ArrivalTime { get; set; } // If null, auto-calculated from route estimated duration
    public string Direction { get; set; } = "Outbound"; // Outbound | Inbound
    public string DaysOfWeek { get; set; } = "Daily";
    public string TripType { get; set; } = "Regular";
}

