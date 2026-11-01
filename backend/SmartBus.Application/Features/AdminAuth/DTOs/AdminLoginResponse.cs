namespace SmartBus.Application.Features.AdminAuth.DTOs;

public class AdminLoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresInMinutes { get; set; }
    public AdminProfileDto Admin { get; set; } = null!;
}

