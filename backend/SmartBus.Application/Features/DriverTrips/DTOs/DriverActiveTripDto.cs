namespace SmartBus.Application.Features.DriverTrips.DTOs;

public class DriverActiveTripDto
{
    public int ScheduleId { get; set; }
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public string Direction { get; set; } = "Outbound";

    public string BusId { get; set; } = string.Empty;
    public string BusRegistrationNumber { get; set; } = string.Empty;
    public int BusCapacity { get; set; }

    public string DepartureTime { get; set; } = string.Empty;
    public string ExpectedArrivalTime { get; set; } = string.Empty;
    public DateTime? ActualStartTimeUtc { get; set; }
    public string TripType { get; set; } = "Regular";
    public string Status { get; set; } = "Active";

    // Waypoint Progression
    public int CurrentStopSequence { get; set; }
    public string? CurrentStopId { get; set; }
    public string? CurrentStopName { get; set; }
    public string? NextStopId { get; set; }
    public string? NextStopName { get; set; }
    public bool IsAtTerminalStop { get; set; }
    public List<DriverWaypointStopDto> AllStops { get; set; } = new();

    // Live Passenger Occupancy
    public int CurrentOccupancy { get; set; }
    public decimal OccupancyRate { get; set; }
    public string CrowdLevel { get; set; } = "Low";
    public int TotalBoarded { get; set; }
    public int TotalAlighted { get; set; }
}

