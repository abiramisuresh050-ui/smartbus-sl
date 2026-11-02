using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.DriverAuth.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class DriverProfileEndpoints
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static IEndpointRouteBuilder MapDriverProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/driver/profile")
            .RequireAuthorization("RequireDriverRole")
            .WithTags("Driver Profile & Cockpit Settings");

        group.MapGet("/", GetDriverProfile)
            .WithName("GetDriverFullProfile")
            .WithSummary("Retrieve detailed profile of the authenticated transit driver");

        group.MapPut("/", UpdateDriverProfile)
            .WithName("UpdateDriverProfile")
            .WithSummary("Update driver dispatch contact number and personal email");

        group.MapPost("/change-password", ChangeDriverPassword)
            .WithName("ChangeDriverPasswordViaProfile")
            .WithSummary("Securely rotate driver cockpit credentials after verifying current password");

        return app;
    }

    public static async Task<IResult> GetDriverProfile(
        ClaimsPrincipal user,
        IApplicationDbContext db)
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
            return Results.NotFound(new { message = "Driver profile not found." });
        }

        return Results.Ok(CreateProfileDto(driver));
    }

    public static async Task<IResult> UpdateDriverProfile(
        [FromBody] UpdateDriverProfileRequest request,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var driverId))
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.ContactNumber) || request.ContactNumber.Trim().Length < 9)
        {
            return Results.BadRequest(new { message = "A valid contact phone number (at least 9 digits) is required." });
        }

        string? normalizedEmail = null;
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (!EmailRegex.IsMatch(normalizedEmail))
            {
                return Results.BadRequest(new { message = "Invalid email format." });
            }

            var emailInUse = await db.Drivers.AnyAsync(d => d.Id != driverId && d.Email != null && d.Email.ToLower() == normalizedEmail);
            if (emailInUse)
            {
                return Results.Conflict(new { message = "Email address is already associated with another driver profile." });
            }
        }

        var driver = await db.Drivers
            .Include(d => d.AssignedBus)
                .ThenInclude(b => b!.CurrentRoute)
            .FirstOrDefaultAsync(d => d.Id == driverId);

        if (driver is null)
        {
            return Results.NotFound(new { message = "Driver profile not found." });
        }

        driver.ContactNumber = request.ContactNumber.Trim();
        driver.Email = normalizedEmail;
        driver.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = "Driver profile updated successfully.",
            driver = CreateProfileDto(driver)
        });
    }

    public static async Task<IResult> ChangeDriverPassword(
        [FromBody] DriverChangePasswordRequest request,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var driverId))
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            return Results.BadRequest(new { message = "Current password is required." });
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
        {
            return Results.BadRequest(new { message = "New password must be at least 6 characters long." });
        }

        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.Id == driverId);
        if (driver is null)
        {
            return Results.NotFound(new { message = "Driver profile not found." });
        }

        var isValid = BCrypt.Net.BCrypt.Verify(request.CurrentPassword, driver.PasswordHash);
        if (!isValid)
        {
            return Results.BadRequest(new { message = "Current password is incorrect." });
        }

        driver.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        driver.MustChangePassword = false;
        driver.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Driver password updated successfully." });
    }

    private static DriverProfileDto CreateProfileDto(Driver driver)
    {
        var route = driver.AssignedBus?.CurrentRoute;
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
            CreatedAtUtc = driver.CreatedAtUtc,
            LastLoginAtUtc = driver.LastLoginAtUtc,
            AssignedBusId = driver.AssignedBusId,
            AssignedBusRegistration = driver.AssignedBus?.RegistrationNumber,
            AssignedBusModel = driver.AssignedBus?.Model,
            AssignedRouteId = route?.RouteId,
            AssignedRouteNumber = route?.RouteNumber,
            AssignedRouteName = route != null ? $"{route.Origin} - {route.Destination}" : null
        };
    }
}

