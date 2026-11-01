namespace SmartBus.Application.Features.PassengerAuth.DTOs;

public class PassengerLoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresInMinutes { get; set; }
    public PassengerProfileDto Passenger { get; set; } = null!;
}

