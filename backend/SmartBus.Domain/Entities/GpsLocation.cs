namespace SmartBus.Domain.Entities;

public class GpsLocation
{
    public long LocationId { get; set; }
    public string BusId { get; set; } = string.Empty;
    public Bus? Bus { get; set; }

    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Producer of the reading (see <see cref="GpsSource"/>). Null for positions that were
    /// not measured, e.g. a bus snapped to a stop's coordinates.
    /// </summary>
    public string? Source { get; set; }
}

public static class GpsSource
{
    public const string Driver = "Driver";
    public const string Simulator = "Simulator";
    public const string Edge = "Edge";

    /// <summary>While a driver ping is younger than this, the simulator leaves the bus alone.</summary>
    public static readonly TimeSpan DriverPriorityWindow = TimeSpan.FromSeconds(60);
}

