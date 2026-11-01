namespace SmartBus.Application.Features.Drivers.DTOs;

public class DriverDto
{
    public int Id { get; set; }
    public string DriverNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string NicNumber { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    public string? AssignedBusId { get; set; }
    public string? AssignedBusRegistration { get; set; }
}

