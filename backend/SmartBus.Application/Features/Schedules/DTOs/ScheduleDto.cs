namespace SmartBus.Application.Features.Schedules.DTOs;

public class ScheduleDto
{
    public int Id { get; set; }

    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public int EstimatedDurationMin { get; set; }
    public decimal TotalDistanceKm { get; set; }

    public string? BusId { get; set; }
    public string? BusRegistrationNumber { get; set; }
    public string? BusModel { get; set; }

    public int? DriverId { get; set; }
    public string? DriverNumber { get; set; }
    public string? DriverName { get; set; }

    public string DepartureTime { get; set; } = string.Empty; // e.g. "06:30"
    public string ArrivalTime { get; set; } = string.Empty; // e.g. "07:45"
    public string Direction { get; set; } = "Outbound"; // Outbound | Inbound
    public string DaysOfWeek { get; set; } = "Daily";
    public string TripType { get; set; } = "Regular";
    public string Status { get; set; } = "Scheduled";
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }
}

