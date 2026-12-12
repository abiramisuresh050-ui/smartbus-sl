namespace SmartBus.Application.Features.PassengerTransit.DTOs;

public class PassengerStopSearchDto
{
    public string StopId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public int SequenceOrder { get; set; }
    public double? DistanceMeters { get; set; }
}

