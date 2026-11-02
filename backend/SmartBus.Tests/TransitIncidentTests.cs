using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Incidents.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Tests;

public class TransitIncidentTests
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

        // Seed Driver
        var driver = new Driver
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
        context.Drivers.Add(driver);

        context.SaveChanges();
        return context;
    }

    private ClaimsPrincipal CreateAdminPrincipal(string adminId = "ADMIN-001")
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, adminId),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim(ClaimTypes.Name, "Dispatcher Admin")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAdminAuth"));
    }

    private ClaimsPrincipal CreateDriverPrincipal(string driverId = "DRIVER-001")
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, driverId),
            new Claim(ClaimTypes.Role, "Driver"),
            new Claim(ClaimTypes.Name, "Sunil Perera")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestDriverAuth"));
    }

    [Fact]
    public async Task Admin_CreateIncident_SuccessfullyLogsIncident()
    {
        using var db = CreateDbContext();
        var admin = CreateAdminPrincipal();

        var request = new CreateIncidentRequest
        {
            Title = "Rajagiriya Flyover Lane Closure",
            Description = "Road resurfacing work causing single-lane bottlenecks towards Battaramulla.",
            IncidentType = "RoadWork",
            Severity = "Medium",
            AffectedRouteId = "ROUTE-750",
            ExpectedDelayMinutes = 15,
            IsPublicBroadcast = true,
            BroadcastHeadline = "Route 750: 15-min delay near Rajagiriya Flyover due to roadworks."
        };

        var result = await AdminIncidentEndpoints.CreateIncident(request, db, admin);

        var created = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);

        var incident = await db.Incidents.FirstOrDefaultAsync(i => i.AffectedRouteId == "ROUTE-750");
        Assert.NotNull(incident);
        Assert.Equal("Active", incident.Status);
        Assert.Equal("RoadWork", incident.IncidentType);
        Assert.True(incident.IsPublicBroadcast);
    }

    [Fact]
    public async Task Admin_CreateIncident_ReturnsBadRequestWhenMissingTitleOrDescription()
    {
        using var db = CreateDbContext();
        var admin = CreateAdminPrincipal();

        var badRequest = new CreateIncidentRequest
        {
            Title = "",
            Description = ""
        };

        var result = await AdminIncidentEndpoints.CreateIncident(badRequest, db, admin);
        var bad = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task Admin_GetIncidents_FiltersByStatusAndSeverity()
    {
        using var db = CreateDbContext();

        db.Incidents.Add(new TransitIncident
        {
            IncidentId = "INC-01",
            Title = "Minor Engine Overheat",
            Description = "Coolant warning on bus.",
            IncidentType = "Breakdown",
            Severity = "Low",
            Status = "Resolved",
            ReportedAtUtc = DateTime.UtcNow
        });

        db.Incidents.Add(new TransitIncident
        {
            IncidentId = "INC-02",
            Title = "Monsoon Flash Flooding",
            Description = "Severe waterlogging near Parliament grounds.",
            IncidentType = "SevereWeather",
            Severity = "Critical",
            Status = "Active",
            ReportedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        // Filter active only
        var activeResult = await AdminIncidentEndpoints.GetIncidents(db, status: "Active");
        var activeOk = Assert.IsAssignableFrom<Ok<List<TransitIncidentDto>>>(activeResult);
        Assert.Single(activeOk.Value!);
        Assert.Equal("INC-02", activeOk.Value![0].IncidentId);

        // Filter critical severity
        var critResult = await AdminIncidentEndpoints.GetIncidents(db, severity: "Critical");
        var critOk = Assert.IsAssignableFrom<Ok<List<TransitIncidentDto>>>(critResult);
        Assert.Single(critOk.Value!);
        Assert.Equal("INC-02", critOk.Value![0].IncidentId);
    }

    [Fact]
    public async Task Admin_UpdateIncident_SetsResolvedStatusAndTimestamp()
    {
        using var db = CreateDbContext();
        var admin = CreateAdminPrincipal();

        var incident = new TransitIncident
        {
            IncidentId = "INC-RESOLVE-01",
            Title = "Flat Tyre Replacement",
            Description = "Replacing rear tyre.",
            IncidentType = "Breakdown",
            Severity = "Medium",
            Status = "Active",
            ReportedAtUtc = DateTime.UtcNow
        };
        db.Incidents.Add(incident);
        await db.SaveChangesAsync();

        var updateReq = new UpdateIncidentRequest
        {
            Status = "Resolved",
            ResolutionNotes = "Tyre replaced by mobile mechanic team. Bus cleared for service."
        };

        var result = await AdminIncidentEndpoints.UpdateIncident("INC-RESOLVE-01", updateReq, db, admin);
        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var updated = await db.Incidents.FindAsync("INC-RESOLVE-01");
        Assert.NotNull(updated);
        Assert.Equal("Resolved", updated.Status);
        Assert.NotNull(updated.ResolvedAtUtc);
        Assert.Contains("mobile mechanic", updated.ResolutionNotes);
    }

    [Fact]
    public async Task Admin_DeleteIncident_RemovesIncidentFromDb()
    {
        using var db = CreateDbContext();

        var incident = new TransitIncident
        {
            IncidentId = "INC-DEL-01",
            Title = "Temporary False Alarm",
            Description = "False indicator sensor.",
            IncidentType = "Breakdown",
            Severity = "Low",
            Status = "Archived"
        };
        db.Incidents.Add(incident);
        await db.SaveChangesAsync();

        var result = await AdminIncidentEndpoints.DeleteIncident("INC-DEL-01", db);
        var okResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var inDb = await db.Incidents.FindAsync("INC-DEL-01");
        Assert.Null(inDb);
    }

    [Fact]
    public async Task Driver_TriggerDriverSos_CreatesCriticalIncidentWithBusAndCoordinates()
    {
        using var db = CreateDbContext();
        var driverUser = CreateDriverPrincipal("1");

        var sosReq = new DriverSosRequest
        {
            Latitude = 6.9015m,
            Longitude = 79.9120m,
            Description = "Medical emergency on bus. Passenger requires immediate ambulance dispatch."
        };

        var result = await DriverIncidentEndpoints.TriggerDriverSos(sosReq, db, driverUser);
        var created = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);

        var incident = await db.Incidents
            .FirstOrDefaultAsync(i => i.ReportedByDriverId == 1);

        Assert.NotNull(incident);
        Assert.Equal("Critical", incident.Severity);
        Assert.Equal("Emergency", incident.IncidentType);
        Assert.Equal("BUS-750-01", incident.AffectedBusId);
        Assert.Equal("ROUTE-750", incident.AffectedRouteId);
        Assert.Contains("Medical emergency", incident.Description);

        // Check GPS ping logged
        var gps = await db.GpsLocations.FirstOrDefaultAsync(g => g.BusId == "BUS-750-01");
        Assert.NotNull(gps);
        Assert.Equal(6.9015m, gps.Latitude);
        Assert.Equal(0m, gps.SpeedKmh);
    }

    [Fact]
    public async Task Driver_ReportIncident_CreatesDriverIncident()
    {
        using var db = CreateDbContext();
        var driverUser = CreateDriverPrincipal("1");

        var reportReq = new DriverReportIncidentRequest
        {
            Title = "Transmission Warning Light Active",
            Description = "Bus gears slipping between Battaramulla and Koswatta.",
            IncidentType = "Breakdown",
            ExpectedDelayMinutes = 20
        };

        var result = await DriverIncidentEndpoints.ReportDriverIncident(reportReq, db, driverUser);
        var created = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);

        var incident = await db.Incidents.FirstOrDefaultAsync(i => i.Title.Contains("Transmission Warning"));
        Assert.NotNull(incident);
        Assert.Equal("Breakdown", incident.IncidentType);
        Assert.Equal(20, incident.ExpectedDelayMinutes);
    }

    [Fact]
    public async Task Passenger_GetPublicTransitAlerts_ReturnsOnlyActivePublicBroadcasts()
    {
        using var db = CreateDbContext();

        // 1. Active & Public -> Should return
        db.Incidents.Add(new TransitIncident
        {
            IncidentId = "ALERT-01",
            Title = "Severe Thunderstorm Warning",
            Description = "Heavy monsoon downpours causing delays across Route 750.",
            IncidentType = "SevereWeather",
            Severity = "High",
            Status = "Active",
            IsPublicBroadcast = true,
            BroadcastHeadline = "Route 750: 20-min weather delays due to flash rains.",
            AffectedRouteId = "ROUTE-750",
            ReportedAtUtc = DateTime.UtcNow
        });

        // 2. Active but Internal only -> Should NOT return
        db.Incidents.Add(new TransitIncident
        {
            IncidentId = "ALERT-02",
            Title = "Driver Shift Overlap Issue",
            Description = "Internal dispatch roster shift discrepancy.",
            IncidentType = "Breakdown",
            Severity = "Low",
            Status = "Active",
            IsPublicBroadcast = false,
            ReportedAtUtc = DateTime.UtcNow
        });

        // 3. Resolved & Public -> Should NOT return
        db.Incidents.Add(new TransitIncident
        {
            IncidentId = "ALERT-03",
            Title = "Cleared Tree Branch",
            Description = "Tree cleared.",
            IncidentType = "Detour",
            Severity = "Medium",
            Status = "Resolved",
            IsPublicBroadcast = true,
            ReportedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        var result = await PassengerTransitEndpoints.GetPublicTransitAlerts(db);
        var okResult = Assert.IsAssignableFrom<Ok<List<PublicTransitAlertDto>>>(result);

        Assert.NotNull(okResult.Value);
        Assert.Single(okResult.Value);
        Assert.Equal("ALERT-01", okResult.Value[0].AlertId);
        Assert.Equal("Route 750: 20-min weather delays due to flash rains.", okResult.Value[0].Headline);
    }
}
