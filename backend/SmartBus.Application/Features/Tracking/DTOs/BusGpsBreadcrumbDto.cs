namespace SmartBus.Application.Features.Tracking.DTOs;

public class BusGpsBreadcrumbDto
{
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public DateTime RecordedAtUtc { get; set; }
}

