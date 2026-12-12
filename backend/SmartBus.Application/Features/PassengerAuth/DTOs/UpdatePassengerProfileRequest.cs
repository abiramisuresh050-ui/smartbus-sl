namespace SmartBus.Application.Features.PassengerAuth.DTOs;

public class UpdatePassengerProfileRequest
{
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? NicNumber { get; set; }
}

