namespace SmartBus.Application.Features.DriverTrips.DTOs;

public class DriverTripSummaryDto
{
    public int ScheduleId { get; set; }
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public string Direction { get; set; } = "Outbound";
    public string DepartureTime { get; set; } = string.Empty;
    public string ArrivalTime { get; set; } = string.Empty;
    public string TripType { get; set; } = "Regular";
    public string Status { get; set; } = "Scheduled";
    public bool IsAssignedToMe { get; set; }
    public int TotalStopsCount { get; set; }
    public int EstimatedDurationMin { get; set; }
    public decimal TotalDistanceKm { get; set; }
}

