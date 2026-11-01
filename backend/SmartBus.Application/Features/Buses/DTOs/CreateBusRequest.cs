namespace SmartBus.Application.Features.Buses.DTOs;

public class CreateBusRequest
{
    public string BusId { get; set; } = string.Empty; // e.g. "BUS-750-03"
    public string RegistrationNumber { get; set; } = string.Empty; // e.g. "ND-5510"
    public int Capacity { get; set; } = 54;
    public string? Model { get; set; } // e.g. "Ashok Leyland Viking", "Tata Marcopolo", "Yutong ZK6118"
    public string? CurrentRouteId { get; set; } // e.g. "ROUTE-750"
    public bool IsActive { get; set; } = true;
}

