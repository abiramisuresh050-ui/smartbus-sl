using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Domain.Entities;

namespace SmartBus.Infrastructure.Data;

public class SmartBusDbContext : DbContext, IApplicationDbContext
{
    public SmartBusDbContext(DbContextOptions<SmartBusDbContext> options) : base(options)
    {
    }

    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Passenger> Passengers => Set<Passenger>();
    public DbSet<Route> Routes => Set<Route>();
    public DbSet<Stop> Stops => Set<Stop>();
    public DbSet<Bus> Buses => Set<Bus>();
    public DbSet<OccupancyLog> OccupancyLogs => Set<OccupancyLog>();
    public DbSet<GpsLocation> GpsLocations => Set<GpsLocation>();
    public DbSet<Schedule> Schedules => Set<Schedule>();
    public DbSet<PassengerFavorite> PassengerFavorites => Set<PassengerFavorite>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<TransitIncident> Incidents => Set<TransitIncident>();
    public DbSet<DriverAttendance> DriverAttendances => Set<DriverAttendance>();
    public DbSet<PassengerReview> PassengerReviews => Set<PassengerReview>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Admin Table Configuration
        modelBuilder.Entity<Admin>(entity =>
        {
            entity.ToTable("Admins");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Username)
                .HasMaxLength(100)
                .IsRequired();
            entity.HasIndex(a => a.Username)
                .IsUnique();

            entity.Property(a => a.Email)
                .HasMaxLength(150)
                .IsRequired();
            entity.HasIndex(a => a.Email)
                .IsUnique();

            entity.Property(a => a.PasswordHash)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(a => a.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(a => a.Role)
                .HasMaxLength(50)
                .HasDefaultValue("Admin")
                .IsRequired();

            entity.Property(a => a.IsActive)
                .HasDefaultValue(true);

            entity.Property(a => a.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");
        });

        // 2. Routes Table Configuration
        modelBuilder.Entity<Route>(entity =>
        {
            entity.ToTable("Routes");
            entity.HasKey(r => r.RouteId);
            entity.Property(r => r.RouteId).HasMaxLength(50);
            entity.Property(r => r.RouteNumber).HasMaxLength(20).IsRequired();
            entity.Property(r => r.Origin).HasMaxLength(100).IsRequired();
            entity.Property(r => r.Destination).HasMaxLength(100).IsRequired();
            entity.Property(r => r.TotalDistanceKm).HasPrecision(8, 2);
            entity.Property(r => r.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        // 3. Stops Table Configuration
        modelBuilder.Entity<Stop>(entity =>
        {
            entity.ToTable("Stops");
            entity.HasKey(s => s.StopId);
            entity.Property(s => s.StopId).HasMaxLength(50);
            entity.Property(s => s.Name).HasMaxLength(100).IsRequired();
            entity.Property(s => s.Latitude).HasPrecision(9, 6);
            entity.Property(s => s.Longitude).HasPrecision(9, 6);

            entity.HasOne(s => s.Route)
                .WithMany(r => r.Stops)
                .HasForeignKey(s => s.RouteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 4. Buses Table Configuration
        modelBuilder.Entity<Bus>(entity =>
        {
            entity.ToTable("Buses");
            entity.HasKey(b => b.BusId);
            entity.Property(b => b.BusId).HasMaxLength(50);
            entity.Property(b => b.RegistrationNumber).HasMaxLength(20).IsRequired();
            entity.HasIndex(b => b.RegistrationNumber).IsUnique();
            entity.Property(b => b.Model).HasMaxLength(50);
            entity.Property(b => b.Capacity).HasDefaultValue(54);
            entity.Property(b => b.IsActive).HasDefaultValue(true);
            entity.Property(b => b.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(b => b.CurrentRoute)
                .WithMany(r => r.Buses)
                .HasForeignKey(b => b.CurrentRouteId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // 5. OccupancyLogs Table Configuration
        modelBuilder.Entity<OccupancyLog>(entity =>
        {
            entity.ToTable("OccupancyLogs");
            entity.HasKey(o => o.LogId);
            entity.Property(o => o.BusId).HasMaxLength(50).IsRequired();
            entity.Property(o => o.OccupancyRate).HasPrecision(5, 2);
            entity.Property(o => o.CrowdLevel).HasMaxLength(20).IsRequired();
            entity.Property(o => o.RecordedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(o => o.Bus)
                .WithMany(b => b.OccupancyLogs)
                .HasForeignKey(o => o.BusId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 6. GpsLocations Table Configuration
        modelBuilder.Entity<GpsLocation>(entity =>
        {
            entity.ToTable("GpsLocations");
            entity.HasKey(g => g.LocationId);
            entity.Property(g => g.BusId).HasMaxLength(50).IsRequired();
            entity.Property(g => g.Latitude).HasPrecision(9, 6);
            entity.Property(g => g.Longitude).HasPrecision(9, 6);
            entity.Property(g => g.SpeedKmh).HasPrecision(5, 2);
            entity.Property(g => g.RecordedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(g => g.Source).HasMaxLength(20);

            entity.HasOne(g => g.Bus)
                .WithMany(b => b.GpsLocations)
                .HasForeignKey(g => g.BusId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 7. Drivers Table Configuration
        modelBuilder.Entity<Driver>(entity =>
        {
            entity.ToTable("Drivers");
            entity.HasKey(d => d.Id);

            entity.Property(d => d.DriverNumber).HasMaxLength(50).IsRequired();
            entity.HasIndex(d => d.DriverNumber).IsUnique();

            entity.Property(d => d.FullName).HasMaxLength(150).IsRequired();

            entity.Property(d => d.NicNumber).HasMaxLength(20).IsRequired();
            entity.HasIndex(d => d.NicNumber).IsUnique();

            entity.Property(d => d.LicenseNumber).HasMaxLength(50).IsRequired();
            entity.HasIndex(d => d.LicenseNumber).IsUnique();

            entity.Property(d => d.ContactNumber).HasMaxLength(30).IsRequired();
            entity.Property(d => d.Email).HasMaxLength(150);
            entity.Property(d => d.PasswordHash).HasMaxLength(256).IsRequired();
            entity.Property(d => d.MustChangePassword).HasDefaultValue(true);

            entity.Property(d => d.IsActive).HasDefaultValue(true);
            entity.Property(d => d.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(d => d.LastLoginAtUtc);

            entity.HasOne(d => d.AssignedBus)
                .WithMany(b => b.Drivers)
                .HasForeignKey(d => d.AssignedBusId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // 8. Passengers Table Configuration
        modelBuilder.Entity<Passenger>(entity =>
        {
            entity.ToTable("Passengers");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.FullName).HasMaxLength(150).IsRequired();

            entity.Property(p => p.Email).HasMaxLength(150).IsRequired();
            entity.HasIndex(p => p.Email).IsUnique();

            entity.Property(p => p.PhoneNumber).HasMaxLength(30).IsRequired();
            entity.HasIndex(p => p.PhoneNumber).IsUnique();

            entity.Property(p => p.NicNumber).HasMaxLength(20);
            entity.Property(p => p.PasswordHash).HasMaxLength(256).IsRequired();

            entity.Property(p => p.IsActive).HasDefaultValue(true);
            entity.Property(p => p.WalletBalance)
                .HasPrecision(18, 2)
                .HasDefaultValue(0.00m);
            entity.Property(p => p.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(p => p.UpdatedAtUtc);
            entity.Property(p => p.LastLoginAtUtc);
        });

        // Passenger reviews: one per passenger, removed with the account
        modelBuilder.Entity<PassengerReview>(entity =>
        {
            entity.ToTable("PassengerReviews");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Comment).HasMaxLength(500).IsRequired();
            entity.HasIndex(r => r.PassengerId).IsUnique();
            entity.HasOne(r => r.Passenger)
                .WithMany()
                .HasForeignKey(r => r.PassengerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 9. Schedules Table Configuration
        modelBuilder.Entity<Schedule>(entity =>
        {
            entity.ToTable("Schedules");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.RouteId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(s => s.BusId)
                .HasMaxLength(50);

            entity.Property(s => s.Direction)
                .HasMaxLength(20)
                .HasDefaultValue("Outbound")
                .IsRequired();

            entity.Property(s => s.DaysOfWeek)
                .HasMaxLength(100)
                .HasDefaultValue("Daily")
                .IsRequired();

            entity.Property(s => s.TripType)
                .HasMaxLength(30)
                .HasDefaultValue("Regular")
                .IsRequired();

            entity.Property(s => s.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Scheduled")
                .IsRequired();

            entity.Property(s => s.IsActive)
                .HasDefaultValue(true);

            entity.Property(s => s.CurrentStopSequence)
                .HasDefaultValue(1);

            entity.Property(s => s.ActualStartTimeUtc);
            entity.Property(s => s.ActualEndTimeUtc);

            entity.Property(s => s.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(s => s.Route)
                .WithMany(r => r.Schedules)
                .HasForeignKey(s => s.RouteId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.Bus)
                .WithMany()
                .HasForeignKey(s => s.BusId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(s => s.Driver)
                .WithMany()
                .HasForeignKey(s => s.DriverId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // 10. PassengerFavorites Table Configuration
        modelBuilder.Entity<PassengerFavorite>(entity =>
        {
            entity.ToTable("PassengerFavorites");
            entity.HasKey(f => f.Id);

            entity.Property(f => f.Type)
                .HasMaxLength(20)
                .HasDefaultValue("Route")
                .IsRequired();

            entity.Property(f => f.CustomLabel)
                .HasMaxLength(100);

            entity.Property(f => f.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(f => f.Passenger)
                .WithMany()
                .HasForeignKey(f => f.PassengerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(f => f.Route)
                .WithMany()
                .HasForeignKey(f => f.RouteId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(f => f.Stop)
                .WithMany()
                .HasForeignKey(f => f.StopId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // 11. Tickets Table Configuration
        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("Tickets");
            entity.HasKey(t => t.Id);

            entity.Property(t => t.TicketNumber)
                .HasMaxLength(50)
                .IsRequired();
            entity.HasIndex(t => t.TicketNumber)
                .IsUnique();

            entity.Property(t => t.RouteId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(t => t.OriginStopId)
                .HasMaxLength(50);

            entity.Property(t => t.DestinationStopId)
                .HasMaxLength(50);

            entity.Property(t => t.TicketType)
                .HasMaxLength(30)
                .HasDefaultValue("SingleRide")
                .IsRequired();

            entity.Property(t => t.FareAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(t => t.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Active")
                .IsRequired();

            entity.Property(t => t.QrPayload)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(t => t.PurchasedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(t => t.ExpiresAtUtc)
                .IsRequired();

            entity.Property(t => t.ValidatedOnBusId)
                .HasMaxLength(50);

            entity.Property(t => t.ValidatedAtStopId)
                .HasMaxLength(50);

            entity.HasOne(t => t.Passenger)
                .WithMany(p => p.Tickets)
                .HasForeignKey(t => t.PassengerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(t => t.Route)
                .WithMany()
                .HasForeignKey(t => t.RouteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.OriginStop)
                .WithMany()
                .HasForeignKey(t => t.OriginStopId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(t => t.DestinationStop)
                .WithMany()
                .HasForeignKey(t => t.DestinationStopId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(t => t.ValidatedByDriver)
                .WithMany()
                .HasForeignKey(t => t.ValidatedByDriverId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(t => t.ValidatedOnBus)
                .WithMany()
                .HasForeignKey(t => t.ValidatedOnBusId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(t => t.ValidatedAtStop)
                .WithMany()
                .HasForeignKey(t => t.ValidatedAtStopId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // 12. WalletTransactions Table Configuration
        modelBuilder.Entity<WalletTransaction>(entity =>
        {
            entity.ToTable("WalletTransactions");
            entity.HasKey(w => w.Id);

            entity.Property(w => w.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(w => w.BalanceAfter)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(w => w.Type)
                .HasMaxLength(30)
                .HasDefaultValue("TopUp")
                .IsRequired();

            entity.Property(w => w.Description)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(w => w.ReferenceNumber)
                .HasMaxLength(100);

            entity.Property(w => w.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(w => w.Passenger)
                .WithMany(p => p.WalletTransactions)
                .HasForeignKey(w => w.PassengerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 13. TransitIncidents Table Configuration
        modelBuilder.Entity<TransitIncident>(entity =>
        {
            entity.ToTable("TransitIncidents");
            entity.HasKey(i => i.IncidentId);

            entity.Property(i => i.Title)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(i => i.Description)
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(i => i.IncidentType)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(i => i.Severity)
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(i => i.Status)
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(i => i.Latitude)
                .HasPrecision(9, 6);

            entity.Property(i => i.Longitude)
                .HasPrecision(9, 6);

            entity.Property(i => i.BroadcastHeadline)
                .HasMaxLength(300);

            entity.Property(i => i.ResolutionNotes)
                .HasMaxLength(2000);

            entity.Property(i => i.ReportedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(i => i.AffectedRoute)
                .WithMany()
                .HasForeignKey(i => i.AffectedRouteId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(i => i.AffectedBus)
                .WithMany()
                .HasForeignKey(i => i.AffectedBusId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(i => i.ReportedByDriver)
                .WithMany()
                .HasForeignKey(i => i.ReportedByDriverId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // 13. Driver Attendance & Roster Configuration
        modelBuilder.Entity<DriverAttendance>(entity =>
        {
            entity.ToTable("DriverAttendances");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.ShiftType)
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(a => a.Status)
                .HasMaxLength(32)
                .HasDefaultValue("Scheduled")
                .IsRequired();

            entity.Property(a => a.AttendanceMethod)
                .HasMaxLength(32)
                .HasDefaultValue("MobileCockpit");

            entity.Property(a => a.TotalHoursWorked)
                .HasPrecision(5, 2);

            entity.Property(a => a.OvertimeHours)
                .HasPrecision(5, 2);

            entity.Property(a => a.Notes)
                .HasMaxLength(500);

            entity.Property(a => a.ApprovedByAdminId)
                .HasMaxLength(64);

            entity.Property(a => a.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(a => a.Driver)
                .WithMany()
                .HasForeignKey(a => a.DriverId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.AssignedBus)
                .WithMany()
                .HasForeignKey(a => a.AssignedBusId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(a => a.AssignedRoute)
                .WithMany()
                .HasForeignKey(a => a.AssignedRouteId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}

