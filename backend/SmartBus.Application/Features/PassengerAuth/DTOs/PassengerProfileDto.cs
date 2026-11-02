namespace SmartBus.Application.Features.PassengerAuth.DTOs;

public class PassengerProfileDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? NicNumber { get; set; }
    public decimal WalletBalance { get; set; }
    public int TotalTicketsPurchased { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
}
