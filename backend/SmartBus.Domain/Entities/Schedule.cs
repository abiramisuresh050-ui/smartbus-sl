namespace SmartBus.Domain.Entities;

public class Schedule
{
    public int Id { get; set; }

    public string RouteId { get; set; } = string.Empty;
    public Route? Route { get; set; }

    public string? BusId { get; set; }
    public Bus? Bus { get; set; }

    public int? DriverId { get; set; }
    public Driver? Driver { get; set; }

    public TimeSpan DepartureTime { get; set; }
    public TimeSpan ArrivalTime { get; set; }

    public string Direction { get; set; } = "Outbound"; // Outbound (Origin -> Destination) or Inbound (Destination -> Origin)
    public string DaysOfWeek { get; set; } = "Daily"; // e.g. "Daily", "Weekday", "Weekend", or "Mon,Tue,Wed,Thu,Fri"
    public string TripType { get; set; } = "Regular"; // Regular, Peak, Express, LateNight
    public string Status { get; set; } = "Scheduled"; // Scheduled, Active, Completed, Cancelled, Delayed
    public bool IsActive { get; set; } = true;

    public int CurrentStopSequence { get; set; } = 1;
    public DateTime? ActualStartTimeUtc { get; set; }
    public DateTime? ActualEndTimeUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

