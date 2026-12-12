namespace SmartBus.Application.Features.DriverTrips.DTOs;

public class DriverOccupancyResultDto
{
    public string BusId { get; set; } = string.Empty;
    public int CurrentOccupancy { get; set; }
    public int Capacity { get; set; }
    public decimal OccupancyRate { get; set; }
    public string CrowdLevel { get; set; } = "Low";
    public int LastInCount { get; set; }
    public int LastOutCount { get; set; }
    public int TotalBoarded { get; set; }
    public int TotalAlighted { get; set; }
    public DateTime RecordedAtUtc { get; set; }
}

