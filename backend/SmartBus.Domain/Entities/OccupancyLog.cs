namespace SmartBus.Domain.Entities;

public class OccupancyLog
{
    public long LogId { get; set; }
    public string BusId { get; set; } = string.Empty;
    public Bus? Bus { get; set; }

    public int InCount { get; set; }
    public int OutCount { get; set; }
    public int CurrentOccupancy { get; set; }
    public decimal OccupancyRate { get; set; }
    public string CrowdLevel { get; set; } = "Low";
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}

