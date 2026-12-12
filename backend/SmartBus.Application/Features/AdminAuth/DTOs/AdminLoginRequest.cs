namespace SmartBus.Application.Features.AdminAuth.DTOs;

public class AdminLoginRequest
{
    public string UsernameOrEmail { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}

