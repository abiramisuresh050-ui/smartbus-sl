using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SmartBus.API.Endpoints;
using SmartBus.API.Services;
using SmartBus.Application.Common;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.AdminAuth.DTOs;
using SmartBus.Application.Features.Simulation;
using SmartBus.Application.Features.Ticketing;
using SmartBus.Infrastructure;
using SmartBus.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Edge device API key may also be supplied as EDGE_API_KEY (see .env.example)
var edgeApiKeyFromEnv = Environment.GetEnvironmentVariable("EDGE_API_KEY");
if (!string.IsNullOrWhiteSpace(edgeApiKeyFromEnv))
{
    builder.Configuration[EdgeApiKeyFilter.ConfigKey] = edgeApiKeyFromEnv;
}

// QR ticket HMAC signing secret comes from configuration only (Ticketing:HmacSecret)
TicketSecurityHelper.Configure(builder.Configuration[TicketSecurityHelper.ConfigKey]);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SmartBus SL Web API",
        Version = "v1",
        Description = "Enterprise Fleet Management & Telemetry API"
    });

    // 🔒 Add JWT Bearer definition to Swagger UI
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token in the text box below.\nExample: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
    });

    // Apply security requirement globally to Swagger operations
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Configure CORS for Frontend Client
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000",
                "http://localhost:5173",
                "http://127.0.0.1:3000",
                "http://127.0.0.1:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddInfrastructureServices(builder.Configuration);

// Road-following route geometry for the maps and the simulator
builder.Services.AddSingleton<IRoadPathProvider, OsrmRoadPathProvider>();

// ETA lookup tables exported from the trained model (route 654); other routes use the timetable formula
builder.Services.AddSingleton<IRouteEtaModel, EtaTableModel>();

// Fleet Live Simulation Engine & Background Runner
// (it skips buses that a camera phone has sent data for in the last minute)
builder.Services.AddSingleton<IEdgeActivityTracker>(_ => new EdgeActivityTracker());
builder.Services.AddSingleton<IFleetSimulationService, FleetSimulationService>();
builder.Services.AddHostedService<FleetSimulationHostedService>();

var app = builder.Build();

// "dotnet run -- seed-routes": load routes from a GeoJSON file into the database, then exit (no web server)
if (args.Contains(RouteGeoJsonSeeder.Command))
{
    Environment.ExitCode = await RouteGeoJsonSeeder.RunCommandAsync(app.Services, args);
    return;
}

// Enable Swagger and Swagger UI
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SmartBus SL API v1");
    c.RoutePrefix = "swagger";
});

// Seed initial admin user if not present in database
await DatabaseSeeder.SeedAdminAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

// =====================================================================
// Admin Authentication Endpoints (/api/admin/auth/*)
// =====================================================================

app.MapPost("/api/admin/auth/login", async (
    AdminLoginRequest request,
    IApplicationDbContext db,
    IJwtTokenGenerator tokenGenerator,
    IConfiguration configuration) =>
{
    if (string.IsNullOrWhiteSpace(request.UsernameOrEmail) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new { message = "Username/Email and password are required." });
    }

    var input = request.UsernameOrEmail.Trim().ToLowerInvariant();

    var admin = await db.Admins.FirstOrDefaultAsync(a => 
        a.Username.ToLower() == input || a.Email.ToLower() == input);

    if (admin is null)
    {
        return Results.Json(new { message = "Invalid credentials." }, statusCode: StatusCodes.Status401Unauthorized);
    }

    if (!admin.IsActive)
    {
        return Results.Json(new { message = "Account is inactive. Please contact system administrator." }, statusCode: StatusCodes.Status403Forbidden);
    }

    var passwordValid = BCrypt.Net.BCrypt.Verify(request.Password, admin.PasswordHash);
    if (!passwordValid)
    {
        return Results.Json(new { message = "Invalid credentials." }, statusCode: StatusCodes.Status401Unauthorized);
    }

    // Update last login timestamp
    admin.LastLoginAtUtc = DateTime.UtcNow;
    await db.SaveChangesAsync();

    var token = tokenGenerator.GenerateToken(admin);
    var expiryMinutes = int.TryParse(configuration["Jwt:ExpiryMinutes"], out var exp) ? exp : 60;

    var response = new AdminLoginResponse
    {
        Token = token,
        TokenType = "Bearer",
        ExpiresInMinutes = expiryMinutes,
        Admin = new AdminProfileDto
        {
            Id = admin.Id,
            Username = admin.Username,
            Email = admin.Email,
            FullName = admin.FullName,
            Role = admin.Role,
            LastLoginAtUtc = admin.LastLoginAtUtc
        }
    };

    return Results.Ok(response);
})
.WithName("AdminLogin")
.WithTags("Admin Auth");

app.MapGet("/api/admin/auth/me", (ClaimsPrincipal user) =>
{
    var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
    var username = user.FindFirstValue(ClaimTypes.Name);
    var email = user.FindFirstValue(ClaimTypes.Email);
    var role = user.FindFirstValue(ClaimTypes.Role);
    var fullName = user.FindFirstValue(ClaimTypes.GivenName);

    return Results.Ok(new
    {
        Id = id,
        Username = username,
        Email = email,
        FullName = fullName,
        Role = role,
        IsAuthenticated = true
    });
})
.RequireAuthorization("RequireAdminRole")
.WithName("GetAdminProfile")
.WithTags("Admin Auth");

// =====================================================================
// Admin Profile & Account Settings Endpoints (/api/admin/profile/*)
// =====================================================================
app.MapAdminProfileEndpoints();

// =====================================================================
// Admin Driver Management Endpoints (/api/admin/drivers/*)
// =====================================================================
app.MapAdminDriverEndpoints();

// =====================================================================
// Admin Passenger & Commuter Management Endpoints (/api/admin/passengers/*)
// =====================================================================
app.MapAdminPassengerEndpoints();

// =====================================================================
// Admin Fleet / Bus Management Endpoints (/api/admin/buses/*)
// =====================================================================
app.MapAdminBusEndpoints();

// =====================================================================
// Admin Route & Stop Management Endpoints (/api/admin/routes/*)
// =====================================================================
app.MapAdminRouteEndpoints();

// =====================================================================
// Admin Schedule & Timetable Management Endpoints (/api/admin/schedules/*)
// =====================================================================
app.MapAdminScheduleEndpoints();

// =====================================================================
// Admin Live Fleet Tracking Endpoints (/api/admin/tracking/*)
// =====================================================================
app.MapAdminTrackingEndpoints();

// =====================================================================
// Admin Live Multi-Bus Simulation Engine (/api/admin/simulation/*)
// =====================================================================
app.MapAdminSimulationEndpoints();

// =====================================================================
// Admin Fleet Analytics & Crowding Insights (/api/admin/analytics/*)
// =====================================================================
app.MapAdminAnalyticsEndpoints();

// =====================================================================
// Admin Incident & Emergency Dispatch (/api/admin/incidents/*)
// =====================================================================
app.MapAdminIncidentEndpoints();

// =====================================================================
// Driver Authentication & Session Endpoints (/api/driver/auth/*)
// =====================================================================
app.MapDriverAuthEndpoints();

// =====================================================================
// Driver Profile & Cockpit Settings Endpoints (/api/driver/profile/*)
// =====================================================================
app.MapDriverProfileEndpoints();

// =====================================================================
// Driver Shift & Live Trip Execution Endpoints (/api/driver/trips/*)
// =====================================================================
app.MapDriverTripEndpoints();

// =====================================================================
// Driver Incident & Emergency SOS Endpoints (/api/driver/incidents/*)
// =====================================================================
app.MapDriverIncidentEndpoints();

// =====================================================================
// Admin Shift Attendance & Daily Roster Management (/api/admin/roster/*)
// =====================================================================
app.MapAdminRosterEndpoints();

// =====================================================================
// Driver Shift Attendance & Cockpit Check-In (/api/driver/attendance/*)
// =====================================================================
app.MapDriverAttendanceEndpoints();

// =====================================================================
// Passenger / Customer Public Registration & Auth (/api/passenger/auth/*)
// =====================================================================
app.MapPassengerAuthEndpoints();

// =====================================================================
// Passenger Profile & Commuter Settings Endpoints (/api/passenger/profile/*)
// =====================================================================
app.MapPassengerProfileEndpoints();

// =====================================================================
// Passenger Transit Live Route Finder & Telemetry (/api/passenger/transit/*)
// =====================================================================
app.MapPassengerTransitEndpoints();

// =====================================================================
// Passenger Digital QR Ticketing & Wallet (/api/passenger/tickets/*, /wallet/*)
// =====================================================================
app.MapPassengerTicketEndpoints();

// Passenger reviews (public list, signed-in submit)
app.MapReviewEndpoints();

// =====================================================================
// Driver / Conductor Contactless QR Validator (/api/driver/validator/*)
// =====================================================================
app.MapDriverValidatorEndpoints();

// =====================================================================
// Edge IoT Bus Telemetry & Crowd Occupancy Ingestion (/api/buses/*)
// =====================================================================
app.MapBusTelemetryEndpoints();

// =====================================================================
// System & Admin Health Status
// =====================================================================

app.MapGet("/api/admin/status", async (IApplicationDbContext db) =>
{
    var adminCount = await db.Admins.CountAsync();
    var hasActiveAdmin = await db.Admins.AnyAsync(a => a.IsActive);

    return Results.Ok(new
    {
        Status = "Healthy",
        AdminTableReady = true,
        AdminCount = adminCount,
        HasActiveAdmin = hasActiveAdmin,
        TimestampUtc = DateTime.UtcNow
    });
})
.WithName("GetAdminStatus")
.WithTags("Admin");

app.MapGet("/", () => Results.Ok(new
{
    Service = "SmartBus SL Web API",
    Version = "1.0.0",
    Status = "Running",
    Documentation = "/swagger"
}))
.WithName("GetSystemRoot")
.WithTags("System");

app.Run();
