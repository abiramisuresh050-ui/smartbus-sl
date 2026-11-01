namespace SmartBus.Application.Features.PassengerAuth.DTOs;

public class PassengerLoginRequest
{
    public string Identifier { get; set; } = string.Empty; // Email, Mobile Phone, or NIC
    public string Password { get; set; } = string.Empty;
}

