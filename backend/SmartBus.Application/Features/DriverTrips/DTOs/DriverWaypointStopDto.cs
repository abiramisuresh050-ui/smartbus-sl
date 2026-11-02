namespace SmartBus.Application.Features.DriverTrips.DTOs;

public class DriverWaypointStopDto
{
    public string StopId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public int SequenceOrder { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsVisited { get; set; }
}

