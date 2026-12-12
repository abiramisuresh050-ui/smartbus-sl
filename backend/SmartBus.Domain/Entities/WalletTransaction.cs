namespace SmartBus.Domain.Entities;

/// <summary>
/// Represents a monetary transaction on a passenger's digital transit wallet (TopUp, FarePayment, Refund).
/// </summary>
public class WalletTransaction
{
    public long Id { get; set; }

    public int PassengerId { get; set; }
    public Passenger? Passenger { get; set; }

    /// <summary>
    /// Monetary change: Positive for credits/top-ups, negative for debits/fare payments.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Digital wallet balance immediately after transaction execution.
    /// </summary>
    public decimal BalanceAfter { get; set; }

    /// <summary>
    /// TopUp, FarePayment, Refund
    /// </summary>
    public string Type { get; set; } = "TopUp";

    public string Description { get; set; } = string.Empty;

    public string? ReferenceNumber { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

