namespace SmartBus.Application.Features.Routes.DTOs;

public class CreateRouteRequest
{
    public string? RouteId { get; set; }
    public string RouteNumber { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public decimal TotalDistanceKm { get; set; }
    public int EstimatedDurationMin { get; set; }
    public List<CreateStopRequest>? InitialStops { get; set; }
}

