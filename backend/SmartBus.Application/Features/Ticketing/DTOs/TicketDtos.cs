namespace SmartBus.Application.Features.Ticketing.DTOs;

public class TicketDto
{
    public long Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;

    public int PassengerId { get; set; }
    public string PassengerName { get; set; } = string.Empty;

    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;

    public string? OriginStopId { get; set; }
    public string? OriginStopName { get; set; }

    public string? DestinationStopId { get; set; }
    public string? DestinationStopName { get; set; }

    public string TicketType { get; set; } = "SingleRide";
    public decimal FareAmount { get; set; }
    public string Status { get; set; } = "Active"; // Active, Validated, Expired, Cancelled

    public string QrPayload { get; set; } = string.Empty;

    public DateTime PurchasedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? ValidatedAtUtc { get; set; }
    public string? ValidatedByDriverName { get; set; }
    public string? ValidatedOnBusRegistration { get; set; }
    public string? ValidatedAtStopName { get; set; }
}

public class PurchaseTicketRequest
{
    public string RouteId { get; set; } = string.Empty;
    public string? OriginStopId { get; set; }
    public string? DestinationStopId { get; set; }
    public string TicketType { get; set; } = "SingleRide"; // SingleRide, RoundTrip, DayPass, WeeklyPass
    public string PaymentSource { get; set; } = "Wallet"; // Wallet or DirectCard
}

public class CancelTicketResponse
{
    public string TicketNumber { get; set; } = string.Empty;
    public decimal RefundedAmount { get; set; }
    public decimal NewWalletBalance { get; set; }
    public DateTime CancelledAtUtc { get; set; }
}

