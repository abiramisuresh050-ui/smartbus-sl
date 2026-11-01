namespace SmartBus.Domain.Entities;

/// <summary>
/// Represents a certified transit driver in the SmartBus fleet.
/// </summary>
public class Driver
{
    public int Id { get; set; }

    public string DriverNumber { get; set; } = string.Empty; // e.g. "DRV-750-01"

    public string FullName { get; set; } = string.Empty;

    public string NicNumber { get; set; } = string.Empty; // Sri Lanka National Identity Card

    public string LicenseNumber { get; set; } = string.Empty;

    public string ContactNumber { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public bool MustChangePassword { get; set; } = true;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public DateTime? LastLoginAtUtc { get; set; }

    // Optional Assigned Bus relationship
    public string? AssignedBusId { get; set; }
    public Bus? AssignedBus { get; set; }
}
