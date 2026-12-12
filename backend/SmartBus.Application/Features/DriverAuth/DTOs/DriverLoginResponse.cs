namespace SmartBus.Application.Features.DriverAuth.DTOs;

public class DriverLoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresInMinutes { get; set; }
    public DriverProfileDto Driver { get; set; } = new();
}

