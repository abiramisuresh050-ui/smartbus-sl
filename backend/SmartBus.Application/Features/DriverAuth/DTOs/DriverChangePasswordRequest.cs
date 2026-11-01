namespace SmartBus.Application.Features.DriverAuth.DTOs;

public class DriverChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

