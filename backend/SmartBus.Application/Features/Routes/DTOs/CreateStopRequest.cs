namespace SmartBus.Application.Features.Routes.DTOs;

public class CreateStopRequest
{
    public string? StopId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public int SequenceOrder { get; set; }
}

