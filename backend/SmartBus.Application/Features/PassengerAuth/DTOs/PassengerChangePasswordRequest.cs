namespace SmartBus.Application.Features.PassengerAuth.DTOs;

public class PassengerChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

