using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartBus.Domain.Entities;

[Table("DriverAttendances")]
public class DriverAttendance
{
    [Key]
    public long Id { get; set; }

    [Required]
    public int DriverId { get; set; }

    [ForeignKey(nameof(DriverId))]
    public Driver? Driver { get; set; }

    [Required]
    public DateTime Date { get; set; } // Shift calendar date (date only)

    [Required]
    [MaxLength(32)]
    public string ShiftType { get; set; } = "MorningShift"; // MorningShift (06:00-14:00), EveningShift (14:00-22:00), FullDay (06:00-18:00), NightShift (22:00-06:00)

    [MaxLength(50)]
    public string? AssignedBusId { get; set; }

    [ForeignKey(nameof(AssignedBusId))]
    public Bus? AssignedBus { get; set; }

    [MaxLength(50)]
    public string? AssignedRouteId { get; set; }

    [ForeignKey(nameof(AssignedRouteId))]
    public Route? AssignedRoute { get; set; }

    public DateTime? ClockInAtUtc { get; set; }

    public DateTime? ClockOutAtUtc { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal? TotalHoursWorked { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal? OvertimeHours { get; set; }

    [Required]
    [MaxLength(32)]
    public string Status { get; set; } = "Scheduled"; // Scheduled, ClockedIn, Completed, Absent, OnLeave

    [MaxLength(32)]
    public string AttendanceMethod { get; set; } = "MobileCockpit"; // MobileCockpit, PIN, Biometric, ManualAdmin

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [MaxLength(64)]
    public string? ApprovedByAdminId { get; set; }
}

