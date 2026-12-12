namespace SmartBus.Application.Features.Buses.DTOs;

public class UpdateBusRequest
{
    public string RegistrationNumber { get; set; } = string.Empty;
    public int Capacity { get; set; } = 54;
    public string? Model { get; set; }
    public string? CurrentRouteId { get; set; }
    public bool IsActive { get; set; } = true;
}

