namespace SmartBus.Application.Features.DriverAuth.DTOs;

public class UpdateDriverProfileRequest
{
    public string ContactNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
}

