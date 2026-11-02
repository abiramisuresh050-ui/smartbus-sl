using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Roster.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class DriverRosterTests
{
    private SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new SmartBusDbContext(options);

        // Seed Route 750
        var route750 = new Route
        {
            RouteId = "ROUTE-750",
            RouteNumber = "750",
            Origin = "Colombo Fort",
            Destination = "Athurugiriya",
            TotalDistanceKm = 22.0m,
            EstimatedDurationMin = 60,
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Routes.Add(route750);

        // Seed Bus
        var bus = new Bus
        {
            BusId = "BUS-750-01",
            RegistrationNumber = "WP-NB-8891",
            Capacity = 50,
            IsActive = true,
            CurrentRouteId = "ROUTE-750",
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Buses.Add(bus);

        // Seed Drivers
        var driver1 = new Driver
        {
            Id = 1,
            DriverNumber = "DRV-1001",
            FullName = "Sunil Perera",
            ContactNumber = "+94771234567",
            LicenseNumber = "B-883921",
            AssignedBusId = "BUS-750-01",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var driver2 = new Driver
        {
            Id = 2,
            DriverNumber = "DRV-1002",
            FullName = "Kamal Gunaratne",
            ContactNumber = "+94779876543",
            LicenseNumber = "B-994102",
            AssignedBusId = "BUS-750-01",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Drivers.AddRange(driver1, driver2);
        context.SaveChanges();

        return context;
    }

    private ClaimsPrincipal CreateAdminPrincipal(string adminId = "ADM-001")
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, adminId),
            new Claim(ClaimTypes.Role, "Admin")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAdminAuth"));
    }

    private ClaimsPrincipal CreateDriverPrincipal(int driverId = 1)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, driverId.ToString()),
            new Claim(ClaimTypes.Role, "Driver")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestDriverAuth"));
    }

    [Fact]
    public async Task AssignShift_ValidRequest_CreatesScheduledShift()
    {
        using var db = CreateDbContext();
        var admin = CreateAdminPrincipal();
        var shiftDate = DateTime.UtcNow.Date.AddDays(1);

        var request = new AssignShiftRequest
        {
            DriverId = 1,
            Date = shiftDate,
            ShiftType = "MorningShift",
            AssignedBusId = "BUS-750-01",
            AssignedRouteId = "ROUTE-750",
            Notes = "Standard peak morning shift"
        };

        var result = await AdminRosterEndpoints.AssignShift(request, db, admin);

        var created = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);

        var savedShift = await db.DriverAttendances.FirstOrDefaultAsync(a => a.DriverId == 1 && a.Date.Date == shiftDate);
        Assert.NotNull(savedShift);
        Assert.Equal("MorningShift", savedShift.ShiftType);
        Assert.Equal("Scheduled", savedShift.Status);
        Assert.Equal("BUS-750-01", savedShift.AssignedBusId);
        Assert.Equal("ROUTE-750", savedShift.AssignedRouteId);
    }

    [Fact]
    public async Task AssignShift_DuplicateDate_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var admin = CreateAdminPrincipal();
        var shiftDate = DateTime.UtcNow.Date.AddDays(2);

        // Pre-create shift
        db.DriverAttendances.Add(new DriverAttendance
        {
            DriverId = 1,
            Date = shiftDate,
            ShiftType = "MorningShift",
            Status = "Scheduled",
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var request = new AssignShiftRequest
        {
            DriverId = 1,
            Date = shiftDate,
            ShiftType = "EveningShift"
        };

        var result = await AdminRosterEndpoints.AssignShift(request, db, admin);

        var conflict = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task GetRoster_FiltersByDateAndStatus_ReturnsMatchingItems()
    {
        using var db = CreateDbContext();
        var today = DateTime.UtcNow.Date;

        db.DriverAttendances.AddRange(
            new DriverAttendance { DriverId = 1, Date = today, ShiftType = "MorningShift", Status = "ClockedIn" },
            new DriverAttendance { DriverId = 2, Date = today, ShiftType = "EveningShift", Status = "Scheduled" },
            new DriverAttendance { DriverId = 1, Date = today.AddDays(1), ShiftType = "MorningShift", Status = "Scheduled" }
        );
        await db.SaveChangesAsync();

        var result = await AdminRosterEndpoints.GetRoster(today, null, null, null, "ClockedIn", null, db);

        var okResult = Assert.IsType<Ok<List<DriverAttendanceDto>>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal(1, okResult.Value[0].DriverId);
        Assert.Equal("ClockedIn", okResult.Value[0].Status);
    }

    [Fact]
    public async Task GetRosterStats_CalculatesKPIsAccurately()
    {
        using var db = CreateDbContext();
        var today = DateTime.UtcNow.Date;

        db.DriverAttendances.AddRange(
            new DriverAttendance
            {
                DriverId = 1,
                Date = today,
                ShiftType = "MorningShift",
                Status = "ClockedIn",
                ClockInAtUtc = DateTime.UtcNow.AddHours(-4)
            },
            new DriverAttendance
            {
                DriverId = 2,
                Date = today,
                ShiftType = "MorningShift",
                Status = "Completed",
                ClockInAtUtc = DateTime.UtcNow.AddHours(-9),
                ClockOutAtUtc = DateTime.UtcNow,
                TotalHoursWorked = 9.0m,
                OvertimeHours = 1.0m
            }
        );
        await db.SaveChangesAsync();

        var result = await AdminRosterEndpoints.GetRosterStats(today, db);

        var okResult = Assert.IsType<Ok<RosterStatsDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.TotalScheduledToday);
        Assert.Equal(1, okResult.Value.CurrentlyClockedIn);
        Assert.Equal(1, okResult.Value.CompletedToday);
        Assert.Equal(9.0m, okResult.Value.TotalHoursWorkedToday);
        Assert.Equal(1.0m, okResult.Value.TotalOvertimeHoursToday);
        Assert.Equal(100.0, okResult.Value.ComplianceRatePercent);
    }

    [Fact]
    public async Task DriverClockIn_ScheduledShift_TransitionsToClockedIn()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);
        var today = DateTime.UtcNow.Date;

        db.DriverAttendances.Add(new DriverAttendance
        {
            DriverId = 1,
            Date = today,
            ShiftType = "MorningShift",
            Status = "Scheduled",
            AssignedBusId = "BUS-750-01",
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var request = new DriverClockInRequest
        {
            AttendanceMethod = "MobileCockpit",
            Notes = "Starting Fort - Athurugiriya morning route"
        };

        var result = await DriverAttendanceEndpoints.ClockIn(request, db, driver);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var shift = await db.DriverAttendances.FirstOrDefaultAsync(a => a.DriverId == 1 && a.Date.Date == today);
        Assert.NotNull(shift);
        Assert.Equal("ClockedIn", shift.Status);
        Assert.NotNull(shift.ClockInAtUtc);
    }

    [Fact]
    public async Task DriverClockIn_AlreadyClockedIn_ReturnsConflict()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);
        var today = DateTime.UtcNow.Date;

        db.DriverAttendances.Add(new DriverAttendance
        {
            DriverId = 1,
            Date = today,
            ShiftType = "MorningShift",
            Status = "ClockedIn",
            ClockInAtUtc = DateTime.UtcNow.AddMinutes(-30)
        });
        await db.SaveChangesAsync();

        var result = await DriverAttendanceEndpoints.ClockIn(new DriverClockInRequest(), db, driver);

        var conflict = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task DriverClockOut_ActiveShift_CalculatesTotalHoursAndOvertime()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);
        var today = DateTime.UtcNow.Date;
        var clockInTime = DateTime.UtcNow.AddHours(-9).AddMinutes(-30); // 9.5 hours ago

        db.DriverAttendances.Add(new DriverAttendance
        {
            DriverId = 1,
            Date = today,
            ShiftType = "MorningShift",
            Status = "ClockedIn",
            ClockInAtUtc = clockInTime
        });
        await db.SaveChangesAsync();

        var request = new DriverClockOutRequest
        {
            Notes = "Completed route safely with vehicle inspection"
        };

        var result = await DriverAttendanceEndpoints.ClockOut(request, db, driver);

        var ok = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);

        var shift = await db.DriverAttendances.FirstOrDefaultAsync(a => a.DriverId == 1 && a.Date.Date == today);
        Assert.NotNull(shift);
        Assert.Equal("Completed", shift.Status);
        Assert.NotNull(shift.ClockOutAtUtc);
        Assert.NotNull(shift.TotalHoursWorked);
        Assert.True(shift.TotalHoursWorked >= 9.4m);
        Assert.NotNull(shift.OvertimeHours);
        Assert.True(shift.OvertimeHours >= 1.4m); // Over 8 standard hours
    }

    [Fact]
    public async Task DriverClockOut_NoActiveShift_ReturnsBadRequest()
    {
        using var db = CreateDbContext();
        var driver = CreateDriverPrincipal(1);

        var result = await DriverAttendanceEndpoints.ClockOut(new DriverClockOutRequest(), db, driver);

        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task BulkGenerateRoster_CreatesWeeklyShiftsAcrossDrivers()
    {
        using var db = CreateDbContext();
        var admin = CreateAdminPrincipal();
        var startDate = DateTime.UtcNow.Date.AddDays(1);

        var request = new BulkGenerateRosterRequest
        {
            StartDate = startDate,
            DaysCount = 7,
            OverwriteExisting = false
        };

        var result = await AdminRosterEndpoints.BulkGenerateRoster(request, db, admin);

        var okResult = Assert.IsType<Ok<BulkGenerateRosterResultDto>>(result);
        Assert.NotNull(okResult.Value);
        Assert.True(okResult.Value.ShiftsCreated > 0);
        Assert.Equal(2, okResult.Value.TotalDriversAssigned);

        var count = await db.DriverAttendances.CountAsync();
        Assert.True(count >= 7);
    }
}
