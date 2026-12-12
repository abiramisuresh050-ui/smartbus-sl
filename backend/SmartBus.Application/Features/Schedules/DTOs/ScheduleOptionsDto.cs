namespace SmartBus.Application.Features.Schedules.DTOs;

public class ScheduleOptionsDto
{
    public List<ScheduleRouteOptionDto> Routes { get; set; } = new();
    public List<ScheduleBusOptionDto> Buses { get; set; } = new();
    public List<ScheduleDriverOptionDto> Drivers { get; set; } = new();
}

public class ScheduleRouteOptionDto
{
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public int EstimatedDurationMin { get; set; }
    public decimal TotalDistanceKm { get; set; }
    public string DisplayName => $"Route {RouteNumber}: {Origin} ↔ {Destination}";
}

public class ScheduleBusOptionDto
{
    public string BusId { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string? Model { get; set; }
    public string? CurrentRouteId { get; set; }
    public string DisplayName => $"{RegistrationNumber} ({BusId})";
}

public class ScheduleDriverOptionDto
{
    public int DriverId { get; set; }
    public string DriverNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? AssignedBusId { get; set; }
    public string DisplayName => $"{FullName} ({DriverNumber})";
}

