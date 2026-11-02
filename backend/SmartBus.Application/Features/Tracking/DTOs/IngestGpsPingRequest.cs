namespace SmartBus.Application.Features.Tracking.DTOs;

public class IngestGpsPingRequest
{
    public string BusId { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public int? CurrentOccupancy { get; set; }
}

