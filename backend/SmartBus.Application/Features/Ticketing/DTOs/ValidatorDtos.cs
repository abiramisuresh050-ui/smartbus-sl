namespace SmartBus.Application.Features.Ticketing.DTOs;

public class ValidateQrScanRequest
{
    public string QrPayload { get; set; } = string.Empty;
    public string? BusId { get; set; }
    public string? StopId { get; set; }
}

public class TicketValidationResultDto
{
    public bool IsValid { get; set; }
    public string Code { get; set; } = "VALID_TICKET"; // VALID_TICKET, WALLET_DEBITED, ALREADY_USED, EXPIRED, ROUTE_MISMATCH, INSUFFICIENT_FUNDS, INVALID_QR
    public string Message { get; set; } = string.Empty;

    public string? TicketNumber { get; set; }
    public string? PassengerName { get; set; }
    public string? TicketType { get; set; }
    public decimal? FareDeducted { get; set; }
    public decimal? RemainingBalance { get; set; }

    public string? RouteNumber { get; set; }
    public string? RouteName { get; set; }
    public DateTime? ValidatedAtUtc { get; set; }
    public int? PassengerCountNow { get; set; }
}

public class ValidatorScanHistoryItemDto
{
    public long Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string PassengerName { get; set; } = string.Empty;
    public string TicketType { get; set; } = "SingleRide";
    public decimal FareAmount { get; set; }
    public string RouteNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Validated";
    public DateTime ValidatedAtUtc { get; set; }
    public string ScanType { get; set; } = "Ticket"; // Ticket or TapPay
}

public class ValidatorShiftSummaryDto
{
    public int DriverId { get; set; }
    public string DriverName { get; set; } = string.Empty;
    public string? BusId { get; set; }
    public string? BusRegistration { get; set; }
    public string? ActiveRouteNumber { get; set; }

    public int TotalScansToday { get; set; }
    public int ValidTicketsCount { get; set; }
    public decimal TotalFareCollected { get; set; }
    public int CurrentOccupancy { get; set; }

    public List<ValidatorScanHistoryItemDto> RecentScans { get; set; } = new();
}

