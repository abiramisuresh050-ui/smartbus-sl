namespace SmartBus.Application.Features.Incidents.DTOs;

public class TransitIncidentDto
{
    public string IncidentId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IncidentType { get; set; } = string.Empty; // Breakdown, Accident, Detour, SevereWeather, RoadWork, CrowdSpike, Emergency
    public string Severity { get; set; } = string.Empty; // Low, Medium, High, Critical
    public string Status { get; set; } = string.Empty; // Active, Investigating, Resolved, Archived
    public string? AffectedRouteId { get; set; }
    public string? AffectedRouteNumber { get; set; }
    public string? AffectedRouteName { get; set; }
    public string? AffectedBusId { get; set; }
    public string? AffectedBusRegistration { get; set; }
    public int? ReportedByDriverId { get; set; }
    public string? ReportedByDriverName { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public int? ExpectedDelayMinutes { get; set; }
    public bool IsPublicBroadcast { get; set; }
    public string? BroadcastHeadline { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTime ReportedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
}

public class CreateIncidentRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IncidentType { get; set; } = "Breakdown";
    public string Severity { get; set; } = "Medium";
    public string? AffectedRouteId { get; set; }
    public string? AffectedBusId { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public int? ExpectedDelayMinutes { get; set; }
    public bool IsPublicBroadcast { get; set; } = false;
    public string? BroadcastHeadline { get; set; }
}

public class UpdateIncidentRequest
{
    public string? Status { get; set; }
    public string? Severity { get; set; }
    public string? ResolutionNotes { get; set; }
    public int? ExpectedDelayMinutes { get; set; }
    public bool? IsPublicBroadcast { get; set; }
    public string? BroadcastHeadline { get; set; }
}

public class DriverSosRequest
{
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? Description { get; set; }
}

public class DriverReportIncidentRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IncidentType { get; set; } = "Breakdown";
    public int? ExpectedDelayMinutes { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
}

public class PublicTransitAlertDto
{
    public string AlertId { get; set; } = string.Empty;
    public string Headline { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IncidentType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string? AffectedRouteId { get; set; }
    public string? AffectedRouteNumber { get; set; }
    public string? AffectedRouteName { get; set; }
    public int? ExpectedDelayMinutes { get; set; }
    public DateTime ReportedAtUtc { get; set; }
}
