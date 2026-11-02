namespace SmartBus.Application.Features.PassengerManagement.DTOs;

public record AdminPassengerDto
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public string? NicNumber { get; init; }
    public bool IsActive { get; init; }
    public decimal WalletBalance { get; init; }
    public int TotalTicketsPurchased { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? LastLoginAtUtc { get; init; }
}

public record PassengerTicketSummaryDto
{
    public long Id { get; init; }
    public string TicketNumber { get; init; } = string.Empty;
    public string RouteNumber { get; init; } = string.Empty;
    public string Origin { get; init; } = string.Empty;
    public string Destination { get; init; } = string.Empty;
    public string TicketType { get; init; } = "SingleRide";
    public decimal FareAmount { get; init; }
    public string Status { get; init; } = "Active";
    public DateTime PurchasedAtUtc { get; init; }
}

public record PassengerWalletTxSummaryDto
{
    public long Id { get; init; }
    public decimal Amount { get; init; }
    public decimal BalanceAfter { get; init; }
    public string Type { get; init; } = "TopUp";
    public string Description { get; init; } = string.Empty;
    public string? ReferenceNumber { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}

public record AdminPassengerDetailDto
{
    public AdminPassengerDto Passenger { get; init; } = null!;
    public List<PassengerTicketSummaryDto> RecentTickets { get; init; } = new();
    public List<PassengerWalletTxSummaryDto> RecentWalletTransactions { get; init; } = new();
}

public record AdjustPassengerWalletRequest
{
    public decimal Amount { get; init; }
    public string? TransactionType { get; init; } // e.g., "Refund", "AdminAdjustment", "CourtesyCredit"
    public string Reason { get; init; } = string.Empty;
}

public record PassengerManagementStatsDto
{
    public int TotalRegisteredPassengers { get; init; }
    public int ActivePassengers { get; init; }
    public int InactivePassengers { get; init; }
    public decimal TotalWalletPoolLkr { get; init; }
    public int TotalTicketsPurchased { get; init; }
}

