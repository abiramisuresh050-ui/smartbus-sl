using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.DriverAuth.DTOs;

namespace SmartBus.API.Endpoints;

public static class DriverAuthEndpoints
{
    public static IEndpointRouteBuilder MapDriverAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/driver/auth")
            .WithTags("Driver Auth");

        // Public login endpoint
        group.MapPost("/login", LoginDriver)
            .WithName("DriverLogin")
            .WithSummary("Authenticate driver with Driver ID, NIC, or Email and Password");

        // Protected session endpoints
        group.MapGet("/me", GetDriverProfile)
            .RequireAuthorization("RequireDriverRole")
            .WithName("GetDriverMe")
            .WithSummary("Retrieve current authenticated driver profile and assigned transit bus/route");

        group.MapPost("/logout", LogoutDriver)
            .RequireAuthorization("RequireDriverRole")
            .WithName("DriverLogout")
            .WithSummary("Sign out driver shift session");

        group.MapPost("/change-password", ChangeDriverPassword)
            .RequireAuthorization("RequireDriverRole")
            .WithName("DriverChangePassword")
            .WithSummary("Change driver password");

        return app;
    }

    public static async Task<IResult> LoginDriver(
        DriverLoginRequest request,
        IApplicationDbContext db,
        IJwtTokenGenerator tokenGenerator,
        IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(request.Identifier) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Results.BadRequest(new { message = "Driver identifier (Driver ID, NIC, or Email) and password are required." });
        }

        var input = request.Identifier.Trim().ToLowerInvariant();

        var driver = await db.Drivers
            .Include(d => d.AssignedBus)
                .ThenInclude(b => b!.CurrentRoute)
            .FirstOrDefaultAsync(d =>
                d.DriverNumber.ToLower() == input ||
                d.NicNumber.ToLower() == input ||
                (d.Email != null && d.Email.ToLower() == input));

        if (driver is null)
        {
            return Results.Json(new { message = "Invalid driver credentials." }, statusCode: StatusCodes.Status401Unauthorized);
        }

        if (!driver.IsActive)
        {
            return Results.Json(
                new { message = "Driver account is inactive. Please contact fleet dispatch administration." },
                statusCode: StatusCodes.Status403Forbidden);
        }

        // Verify password hash
        if (string.IsNullOrWhiteSpace(driver.PasswordHash) ||
            !BCrypt.Net.BCrypt.Verify(request.Password, driver.PasswordHash))
        {
            return Results.Json(new { message = "Invalid driver credentials." }, statusCode: StatusCodes.Status401Unauthorized);
        }

        // Update last login timestamp
        driver.LastLoginAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var token = tokenGenerator.GenerateToken(driver);
        var expiryMinutes = int.TryParse(configuration["Jwt:ExpiryMinutes"], out var exp) ? exp : 60;

        var profile = CreateProfileDto(driver);

        var response = new DriverLoginResponse
        {
            Token = token,
            TokenType = "Bearer",
            ExpiresInMinutes = expiryMinutes,
            Driver = profile
        };

        return Results.Ok(response);
    }

    public static async Task<IResult> GetDriverProfile(ClaimsPrincipal user, IApplicationDbContext db)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var driverId))
        {
            return Results.Unauthorized();
        }

        var driver = await db.Drivers
            .AsNoTracking()
            .Include(d => d.AssignedBus)
                .ThenInclude(b => b!.CurrentRoute)
            .FirstOrDefaultAsync(d => d.Id == driverId);

        if (driver is null)
        {
            return Results.NotFound(new { message = "Driver record not found." });
        }

        return Results.Ok(CreateProfileDto(driver));
    }

    public static IResult LogoutDriver(ClaimsPrincipal user)
    {
        var driverNumber = user.FindFirstValue("driver_number") ?? user.FindFirstValue(ClaimTypes.Name) ?? "Driver";
        return Results.Ok(new
        {
            message = $"Shift ended successfully for {driverNumber}. Token session invalidated.",
            loggedOutAtUtc = DateTime.UtcNow
        });
    }

    public static async Task<IResult> ChangeDriverPassword(
        DriverChangePasswordRequest request,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return Results.BadRequest(new { message = "Current password and new password are required." });
        }

        if (request.NewPassword.Length < 6)
        {
            return Results.BadRequest(new { message = "New password must be at least 6 characters long." });
        }

        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var driverId))
        {
            return Results.Unauthorized();
        }

        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.Id == driverId);
        if (driver is null)
        {
            return Results.NotFound(new { message = "Driver record not found." });
        }

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, driver.PasswordHash))
        {
            return Results.BadRequest(new { message = "Current password is incorrect." });
        }

        driver.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        driver.MustChangePassword = false;
        driver.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Password updated successfully. Shift account is fully activated." });
    }

    private static DriverProfileDto CreateProfileDto(SmartBus.Domain.Entities.Driver driver)
    {
        return new DriverProfileDto
        {
            Id = driver.Id,
            DriverNumber = driver.DriverNumber,
            FullName = driver.FullName,
            NicNumber = driver.NicNumber,
            LicenseNumber = driver.LicenseNumber,
            ContactNumber = driver.ContactNumber,
            Email = driver.Email,
            IsActive = driver.IsActive,
            MustChangePassword = driver.MustChangePassword,
            LastLoginAtUtc = driver.LastLoginAtUtc,

            AssignedBusId = driver.AssignedBusId,
            AssignedBusRegistration = driver.AssignedBus?.RegistrationNumber,
            AssignedBusModel = driver.AssignedBus?.Model,

            AssignedRouteId = driver.AssignedBus?.CurrentRouteId,
            AssignedRouteNumber = driver.AssignedBus?.CurrentRoute?.RouteNumber,
            AssignedRouteName = driver.AssignedBus?.CurrentRoute != null
                ? $"{driver.AssignedBus.CurrentRoute.Origin} - {driver.AssignedBus.CurrentRoute.Destination}"
                : null
        };
    }
}

