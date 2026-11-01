namespace SmartBus.Application.Features.Buses.DTOs;

public class BusDto
{
    public string BusId { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public int Capacity { get; set; } = 54;
    public string? Model { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public string? CurrentRouteId { get; set; }
    public string? CurrentRouteNumber { get; set; }
    public string? CurrentRouteName { get; set; }

    public int AssignedDriversCount { get; set; }
    public List<string> AssignedDriverNames { get; set; } = new();
}

