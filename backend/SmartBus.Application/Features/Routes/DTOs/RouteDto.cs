namespace SmartBus.Application.Features.Routes.DTOs;

public class RouteDto
{
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public decimal TotalDistanceKm { get; set; }
    public int EstimatedDurationMin { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public int StopsCount { get; set; }
    public int ActiveBusesCount { get; set; }
    public List<StopDto> Stops { get; set; } = new();
    public List<RouteAssignedBusDto> AssignedBuses { get; set; } = new();
}

public class RouteAssignedBusDto
{
    public string BusId { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string? Model { get; set; }
    public int Capacity { get; set; }
    public bool IsActive { get; set; }
}

