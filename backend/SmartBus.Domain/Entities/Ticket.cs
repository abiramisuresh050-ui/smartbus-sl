namespace SmartBus.Domain.Entities;

/// <summary>
/// Represents a digital transit ticket purchased by a passenger, containing a cryptographically verifiable QR payload.
/// </summary>
public class Ticket
{
    public long Id { get; set; }

    /// <summary>
    /// Human-readable unique ticket serial number, e.g. "TKT-20261102-A7F92C"
    /// </summary>
    public string TicketNumber { get; set; } = string.Empty;

    public int PassengerId { get; set; }
    public Passenger? Passenger { get; set; }

    public string RouteId { get; set; } = string.Empty;
    public Route? Route { get; set; }

    public string? OriginStopId { get; set; }
    public Stop? OriginStop { get; set; }

    public string? DestinationStopId { get; set; }
    public Stop? DestinationStop { get; set; }

    /// <summary>
    /// SingleRide, RoundTrip, DayPass, WeeklyPass
    /// </summary>
    public string TicketType { get; set; } = "SingleRide";

    /// <summary>
    /// Total fare paid in LKR
    /// </summary>
    public decimal FareAmount { get; set; }

    /// <summary>
    /// Active, Validated, Expired, Cancelled
    /// </summary>
    public string Status { get; set; } = "Active";

    /// <summary>
    /// Cryptographic or signed payload rendered into the QR code
    /// </summary>
    public string QrPayload { get; set; } = string.Empty;

    public DateTime PurchasedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }

    // Validation metadata
    public DateTime? ValidatedAtUtc { get; set; }

    public int? ValidatedByDriverId { get; set; }
    public Driver? ValidatedByDriver { get; set; }

    public string? ValidatedOnBusId { get; set; }
    public Bus? ValidatedOnBus { get; set; }

    public string? ValidatedAtStopId { get; set; }
    public Stop? ValidatedAtStop { get; set; }
}

