namespace SmartBus.Application.Features.AdminAuth.DTOs;

public class AdminChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

