namespace SmartBus.Application.Features.DriverTrips.DTOs;

public class DriverGpsUpdateRequest
{
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
}

public class TripStatusUpdateRequest
{
    public string Status { get; set; } = "Active"; // Active, Completed, Delayed, Cancelled
    public string? Notes { get; set; }
}

