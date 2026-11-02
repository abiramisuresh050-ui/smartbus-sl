namespace SmartBus.Application.Features.Ticketing.DTOs;

public class WalletSummaryDto
{
    public int PassengerId { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public decimal WalletBalance { get; set; }
    public int ActiveTicketsCount { get; set; }
    public int TotalRidesCount { get; set; }
    public List<WalletTransactionDto> RecentTransactions { get; set; } = new();
}

public class TopUpWalletRequest
{
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "CreditCard"; // CreditCard, DebitCard, BankTransfer, MobilePay
    public string? PaymentReference { get; set; }
}

public class WalletTransactionDto
{
    public long Id { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Type { get; set; } = "TopUp"; // TopUp, FarePayment, Refund
    public string Description { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

