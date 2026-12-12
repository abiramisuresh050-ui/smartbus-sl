namespace SmartBus.Domain.Entities;

/// <summary>
/// Represents a passenger's bookmarked or favorite route corridor or transit station.
/// </summary>
public class PassengerFavorite
{
    public int Id { get; set; }

    public int PassengerId { get; set; }
    public Passenger? Passenger { get; set; }

    /// <summary>
    /// Type of favorite: "Route" or "Stop"
    /// </summary>
    public string Type { get; set; } = "Route";

    public string? RouteId { get; set; }
    public Route? Route { get; set; }

    public string? StopId { get; set; }
    public Stop? Stop { get; set; }

    /// <summary>
    /// Optional user-friendly nickname, e.g. "Work Commute", "Home Station", "University"
    /// </summary>
    public string? CustomLabel { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

