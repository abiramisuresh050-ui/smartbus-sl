namespace SmartBus.Application.Features.Drivers.DTOs;

public class UpdateDriverRequest
{
    public string? DriverNumber { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string NicNumber { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
    public string? AssignedBusId { get; set; }
}
