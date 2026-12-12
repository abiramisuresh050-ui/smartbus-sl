using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartBus.API.Endpoints;
using SmartBus.Application.Features.Telemetry.DTOs;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using SmartBus.Infrastructure.Authentication;
using Xunit;

namespace SmartBus.Tests;

/// <summary>
/// Verifies that the edge telemetry endpoints are protected by the X-API-KEY filter.
/// Each request runs through <see cref="EdgeApiKeyFilter"/> and then the real endpoint handler.
/// </summary>
public class EdgeApiKeyFilterTests
{
    private const string ValidKey = "test-edge-key-123";
    private const string BusId = "BUS-750-01";

    private static IConfiguration CreateConfiguration(string? apiKey = ValidKey)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EdgeApiKeyFilter.ConfigKey] = apiKey
            })
            .Build();
    }

    private static SmartBusDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmartBusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new SmartBusDbContext(options);
        db.Buses.Add(new Bus
        {
            BusId = BusId,
            RegistrationNumber = "NP-ND-4521",
            Capacity = 50,
            Model = "Ashok Leyland Viking",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });
        db.SaveChanges();
        return db;
    }

    private static HttpContext CreateHttpContext(string? apiKey = null, string? role = null)
    {
        var httpContext = new DefaultHttpContext();
        if (apiKey != null)
        {
            httpContext.Request.Headers[EdgeApiKeyFilter.HeaderName] = apiKey;
        }
        if (role != null)
        {
            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, role) }, "Test");
            httpContext.User = new ClaimsPrincipal(identity);
        }
        return httpContext;
    }

    private static async Task<int?> InvokeAsync(
        EdgeApiKeyFilter filter,
        HttpContext httpContext,
        Func<Task<IResult>> handler)
    {
        var context = new DefaultEndpointFilterInvocationContext(httpContext);
        var result = await filter.InvokeAsync(context, async _ => await handler());
        return Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode;
    }

    // Each POST endpoint protected by the filter, wired to its real handler
    public static TheoryData<string> ProtectedEndpoints => new() { "occupancy", "location", "reset-occupancy" };

    private static Func<Task<IResult>> HandlerFor(string endpoint, SmartBusDbContext db) => endpoint switch
    {
        "occupancy" => () => BusTelemetryEndpoints.IngestOccupancyTelemetry(
            BusId, new BusOccupancyTelemetryRequest { InDelta = 5 }, db),
        "location" => () => BusTelemetryEndpoints.IngestLocationTelemetry(
            BusId, new BusLocationTelemetryRequest { Latitude = 9.66m, Longitude = 80.02m, SpeedKmh = 30m }, db),
        "reset-occupancy" => () => BusTelemetryEndpoints.ResetBusOccupancy(BusId, db),
        _ => throw new ArgumentOutOfRangeException(nameof(endpoint))
    };

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task ProtectedEndpoint_WithoutApiKey_Returns401AndDoesNotWrite(string endpoint)
    {
        using var db = CreateDbContext();
        var filter = new EdgeApiKeyFilter(CreateConfiguration(), allowStaffUsers: endpoint == "reset-occupancy");

        var status = await InvokeAsync(filter, CreateHttpContext(), HandlerFor(endpoint, db));

        Assert.Equal(StatusCodes.Status401Unauthorized, status);
        Assert.Empty(db.OccupancyLogs);
        Assert.Empty(db.GpsLocations);
    }

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task ProtectedEndpoint_WithWrongApiKey_Returns401AndDoesNotWrite(string endpoint)
    {
        using var db = CreateDbContext();
        var filter = new EdgeApiKeyFilter(CreateConfiguration(), allowStaffUsers: endpoint == "reset-occupancy");

        var status = await InvokeAsync(filter, CreateHttpContext(apiKey: "wrong-key"), HandlerFor(endpoint, db));

        Assert.Equal(StatusCodes.Status401Unauthorized, status);
        Assert.Empty(db.OccupancyLogs);
        Assert.Empty(db.GpsLocations);
    }

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task ProtectedEndpoint_WithCorrectApiKey_Returns200(string endpoint)
    {
        using var db = CreateDbContext();
        var filter = new EdgeApiKeyFilter(CreateConfiguration(), allowStaffUsers: endpoint == "reset-occupancy");

        var status = await InvokeAsync(filter, CreateHttpContext(apiKey: ValidKey), HandlerFor(endpoint, db));

        Assert.Equal(StatusCodes.Status200OK, status);
    }

    [Fact]
    public async Task Filter_WhenServerKeyNotConfigured_RejectsEveryRequest()
    {
        using var db = CreateDbContext();
        var filter = new EdgeApiKeyFilter(CreateConfiguration(apiKey: null));

        Assert.Equal(StatusCodes.Status401Unauthorized,
            await InvokeAsync(filter, CreateHttpContext(apiKey: ""), HandlerFor("occupancy", db)));
        Assert.Equal(StatusCodes.Status401Unauthorized,
            await InvokeAsync(filter, CreateHttpContext(apiKey: ValidKey), HandlerFor("occupancy", db)));
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Driver")]
    public async Task ResetOccupancy_SignedInStaffWithoutApiKey_Returns200(string role)
    {
        using var db = CreateDbContext();
        var filter = new EdgeApiKeyFilter(CreateConfiguration(), allowStaffUsers: true);

        var status = await InvokeAsync(filter, CreateHttpContext(role: role), HandlerFor("reset-occupancy", db));

        Assert.Equal(StatusCodes.Status200OK, status);
    }

    [Fact]
    public async Task ResetOccupancy_SignedInPassengerWithoutApiKey_Returns401()
    {
        using var db = CreateDbContext();
        var filter = new EdgeApiKeyFilter(CreateConfiguration(), allowStaffUsers: true);

        var status = await InvokeAsync(filter, CreateHttpContext(role: "Passenger"), HandlerFor("reset-occupancy", db));

        Assert.Equal(StatusCodes.Status401Unauthorized, status);
    }

    [Fact]
    public async Task IngestEndpoints_IgnoreStaffJwt_StillRequireApiKey()
    {
        using var db = CreateDbContext();
        var filter = new EdgeApiKeyFilter(CreateConfiguration());

        var status = await InvokeAsync(filter, CreateHttpContext(role: "Admin"), HandlerFor("occupancy", db));

        Assert.Equal(StatusCodes.Status401Unauthorized, status);
    }

    [Fact]
    public void JwtTokenGenerator_WithoutSecretKeyInConfiguration_Throws()
    {
        var generator = new JwtTokenGenerator(CreateConfiguration());
        var admin = new Admin { Id = 1, Username = "admin", Email = "a@b.lk", FullName = "A", Role = "Admin" };

        Assert.Throws<InvalidOperationException>(() => generator.GenerateToken(admin));
    }
}
