namespace SmartBus.Application.Features.Telemetry.DTOs;

/// <summary>
/// Telemetry ingestion payload emitted by edge computer vision nodes (YOLOv8 + ByteTrack).
/// </summary>
public class BusOccupancyTelemetryRequest
{
    public int? InCount { get; set; }
    public int? OutCount { get; set; }
    public int? InDelta { get; set; }
    public int? OutDelta { get; set; }
    public int? CurrentOccupancy { get; set; }
    public decimal? OccupancyRate { get; set; }
    public string? CrowdLevel { get; set; }
    public DateTime? TimestampUtc { get; set; }
}

/// <summary>
/// GPS coordinates and speed telemetry emitted by transit edge nodes.
/// </summary>
public class BusLocationTelemetryRequest
{
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public DateTime? TimestampUtc { get; set; }
}

/// <summary>
/// Verified occupancy and crowd classification state returned by the server.
/// </summary>
public class BusOccupancyTelemetryDto
{
    public string BusId { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public int CurrentOccupancy { get; set; }
    public int Capacity { get; set; }
    public int SeatsAvailable { get; set; }
    public decimal OccupancyRate { get; set; }
    public string CrowdLevel { get; set; } = "Low";
    public int TotalInCount { get; set; }
    public int TotalOutCount { get; set; }
    public DateTime RecordedAtUtc { get; set; }
    public bool TerminalReset { get; set; }
}

/// <summary>
/// Current GPS positioning snapshot returned by the server.
/// </summary>
public class BusLocationTelemetryDto
{
    public string BusId { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public bool IsMoving => SpeedKmh > 3.0m;
    public DateTime RecordedAtUtc { get; set; }
}

