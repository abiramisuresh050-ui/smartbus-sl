namespace SmartBus.Domain.Entities;

public class Bus
{
    public string BusId { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public int Capacity { get; set; } = 54;
    public string? Model { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string? CurrentRouteId { get; set; }
    public Route? CurrentRoute { get; set; }

    public ICollection<OccupancyLog> OccupancyLogs { get; set; } = new List<OccupancyLog>();
    public ICollection<GpsLocation> GpsLocations { get; set; } = new List<GpsLocation>();
    public ICollection<Driver> Drivers { get; set; } = new List<Driver>();
}

