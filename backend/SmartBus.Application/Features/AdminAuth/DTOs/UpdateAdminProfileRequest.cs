namespace SmartBus.Application.Features.AdminAuth.DTOs;

public class UpdateAdminProfileRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

