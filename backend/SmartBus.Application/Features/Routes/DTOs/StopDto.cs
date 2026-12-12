namespace SmartBus.Application.Features.Routes.DTOs;

public class StopDto
{
    public string StopId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public int SequenceOrder { get; set; }
    public string RouteId { get; set; } = string.Empty;
}

