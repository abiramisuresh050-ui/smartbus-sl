namespace SmartBus.Application.Features.Tracking.DTOs;

public class LiveBusTelemetryDto
{
    public string BusId { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string? Model { get; set; }
    public int Capacity { get; set; }
    public bool IsActive { get; set; }

    // Corridor & Route Information
    public string? CurrentRouteId { get; set; }
    public string? CurrentRouteNumber { get; set; }
    public string? CurrentRouteName { get; set; }

    // Assigned Driver Information
    public int? AssignedDriverId { get; set; }
    public string? AssignedDriverName { get; set; }
    public string? AssignedDriverNumber { get; set; }
    public string? AssignedDriverContact { get; set; }

    // Live GPS & Speed Telemetry
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public DateTime? LastRecordedAtUtc { get; set; }
    public int? SecondsSinceLastPing { get; set; }
    public bool IsMoving => SpeedKmh > 3.0m;

    // Live Passenger Occupancy & Crowd Level
    public int CurrentOccupancy { get; set; }
    public decimal OccupancyRate { get; set; }
    public string CrowdLevel { get; set; } = "Low"; // Low, Medium, High, Full

    // Operating Telemetry State
    public string TelemetryStatus { get; set; } = "Offline"; // Moving, Stationary, Idle, Offline
}

