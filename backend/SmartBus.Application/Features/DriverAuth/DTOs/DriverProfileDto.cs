namespace SmartBus.Application.Features.DriverAuth.DTOs;

public class DriverProfileDto
{
    public int Id { get; set; }
    public string DriverNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string NicNumber { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    // Assigned Fleet Vehicle Context
    public string? AssignedBusId { get; set; }
    public string? AssignedBusRegistration { get; set; }
    public string? AssignedBusModel { get; set; }

    // Assigned Route Context
    public string? AssignedRouteId { get; set; }
    public string? AssignedRouteNumber { get; set; }
    public string? AssignedRouteName { get; set; }
}

