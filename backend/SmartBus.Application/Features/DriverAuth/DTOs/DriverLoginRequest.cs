namespace SmartBus.Application.Features.DriverAuth.DTOs;

public class DriverLoginRequest
{
    /// <summary>
    /// Can be DriverNumber (e.g. "DRV-750-01"), NIC Number, or Email
    /// </summary>
    public string Identifier { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}

