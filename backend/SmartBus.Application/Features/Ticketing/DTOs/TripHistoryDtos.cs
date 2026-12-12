namespace SmartBus.Application.Features.Ticketing.DTOs;

public class PassengerTripHistoryResponseDto
{
    public int TotalTripsCompleted { get; set; }
    public decimal TotalDistanceTraveledKm { get; set; }
    public decimal TotalFareSpentLkr { get; set; }
    public List<PassengerTripHistoryItemDto> Trips { get; set; } = new();
}

public class PassengerTripHistoryItemDto
{
    public long TicketId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string? OriginStopName { get; set; }
    public string? DestinationStopName { get; set; }
    public string TicketType { get; set; } = "SingleRide";
    public decimal FarePaidLkr { get; set; }
    public string Status { get; set; } = "Validated"; // Validated, Expired, Active
    public DateTime PurchasedAtUtc { get; set; }
    public DateTime? ValidatedAtUtc { get; set; }
    public string? ValidatedByDriverName { get; set; }
    public string? ValidatedOnBusRegistration { get; set; }
    public decimal EstimatedDistanceKm { get; set; }
    public bool HasTaxReceipt { get; set; } = true;
}

public class TransitTaxReceiptDto
{
    public string ReceiptNumber { get; set; } = string.Empty;
    public string TicketNumber { get; set; } = string.Empty;
    public DateTime IssuedAtUtc { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public string? PassengerEmail { get; set; }
    public string? PassengerNic { get; set; }
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string OriginStation { get; set; } = string.Empty;
    public string DestinationStation { get; set; } = string.Empty;
    public DateTime? BoardingTimestampUtc { get; set; }
    public string? ValidatedOnBusRegistration { get; set; }
    public string? DriverName { get; set; }
    public string? DriverNumber { get; set; }
    public decimal BaseFareLkr { get; set; }
    public decimal VatLkr { get; set; } = 0.00m;
    public decimal TotalPaidLkr { get; set; }
    public string PaymentSource { get; set; } = "SmartBus Digital Transit Wallet";
    public string SecurityValidationSeal { get; set; } = string.Empty;
    public string NtcPermitCode { get; set; } = "NTC-SL-2026-METRO-001";
    public bool IsOfficialGovtValid { get; set; } = true;
}

