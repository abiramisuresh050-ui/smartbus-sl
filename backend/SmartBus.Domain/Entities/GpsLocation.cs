namespace SmartBus.Domain.Entities;

public class GpsLocation
{
    public long LocationId { get; set; }
    public string BusId { get; set; } = string.Empty;
    public Bus? Bus { get; set; }

    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}

