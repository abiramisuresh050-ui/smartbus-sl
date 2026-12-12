namespace SmartBus.Domain.Entities;

public class Route
{
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public decimal TotalDistanceKm { get; set; }
    public int EstimatedDurationMin { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<Stop> Stops { get; set; } = new List<Stop>();
    public ICollection<Bus> Buses { get; set; } = new List<Bus>();
    public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
}

