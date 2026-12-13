namespace SmartBus.Application.Features.Tracking.DTOs;

public class CorridorStopMapDto
{
    public string StopId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public int SequenceOrder { get; set; }
}

public class RouteCorridorMapDto
{
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public decimal TotalDistanceKm { get; set; }
    public int EstimatedDurationMin { get; set; }
    public List<CorridorStopMapDto> Stops { get; set; } = new();
    /// <summary>Road geometry through the stops as [latitude, longitude] points.</summary>
    public List<double[]> Path { get; set; } = new();
    /// <summary>False while <see cref="Path"/> is straight lines because road routing was unavailable.</summary>
    public bool IsRoadPath { get; set; }
}

