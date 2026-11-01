namespace SmartBus.Application.Features.Buses.DTOs;

public class RouteOptionDto
{
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public string DisplayName => $"Route {RouteNumber}: {Origin} ↔ {Destination}";
}

