using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartBus.Domain.Entities;

[Table("TransitIncidents")]
public class TransitIncident
{
    [Key]
    [MaxLength(64)]
    public string IncidentId { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string IncidentType { get; set; } = "Breakdown"; // Breakdown, Accident, Detour, SevereWeather, RoadWork, CrowdSpike, Emergency

    [Required]
    [MaxLength(32)]
    public string Severity { get; set; } = "Medium"; // Low, Medium, High, Critical

    [Required]
    [MaxLength(32)]
    public string Status { get; set; } = "Active"; // Active, Investigating, Resolved, Archived

    [MaxLength(50)]
    public string? AffectedRouteId { get; set; }

    [ForeignKey(nameof(AffectedRouteId))]
    public Route? AffectedRoute { get; set; }

    [MaxLength(50)]
    public string? AffectedBusId { get; set; }

    [ForeignKey(nameof(AffectedBusId))]
    public Bus? AffectedBus { get; set; }

    public int? ReportedByDriverId { get; set; }

    [ForeignKey(nameof(ReportedByDriverId))]
    public Driver? ReportedByDriver { get; set; }

    [Column(TypeName = "decimal(9, 6)")]
    public decimal? Latitude { get; set; }

    [Column(TypeName = "decimal(9, 6)")]
    public decimal? Longitude { get; set; }

    public int? ExpectedDelayMinutes { get; set; }

    public bool IsPublicBroadcast { get; set; } = false;

    [MaxLength(300)]
    public string? BroadcastHeadline { get; set; }

    [MaxLength(2000)]
    public string? ResolutionNotes { get; set; }

    public DateTime ReportedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ResolvedAtUtc { get; set; }

    [MaxLength(64)]
    public string? UpdatedByAdminId { get; set; }
}
