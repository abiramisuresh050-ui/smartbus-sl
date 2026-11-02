namespace SmartBus.Domain.Entities;

/// <summary>
/// Represents a registered public passenger / customer using the SmartBus transit service.
/// </summary>
public class Passenger
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string? NicNumber { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Digital wallet balance in LKR for contactless tap-to-pay and ticket purchases.
    /// </summary>
    public decimal WalletBalance { get; set; } = 0.00m;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public DateTime? LastLoginAtUtc { get; set; }

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    public ICollection<WalletTransaction> WalletTransactions { get; set; } = new List<WalletTransaction>();
}

