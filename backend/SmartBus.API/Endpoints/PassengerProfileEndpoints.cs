using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.PassengerAuth.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class PassengerProfileEndpoints
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static IEndpointRouteBuilder MapPassengerProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/passenger/profile")
            .RequireAuthorization("RequirePassengerRole")
            .WithTags("Passenger Profile & Commuter Settings");

        group.MapGet("/", GetPassengerProfile)
            .WithName("GetPassengerFullProfile")
            .WithSummary("Retrieve detailed profile and digital commuter card for authenticated passenger");

        group.MapPut("/", UpdatePassengerProfile)
            .WithName("UpdatePassengerProfile")
            .WithSummary("Update passenger contact information, mobile phone, and notification email");

        group.MapPost("/change-password", ChangePassengerPassword)
            .WithName("ChangePassengerPasswordViaProfile")
            .WithSummary("Securely update commuter account password after verifying current credentials");

        return app;
    }

    public static async Task<IResult> GetPassengerProfile(
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var passengerId))
        {
            return Results.Unauthorized();
        }

        var passenger = await db.Passengers
            .AsNoTracking()
            .Include(p => p.Tickets)
            .FirstOrDefaultAsync(p => p.Id == passengerId);

        if (passenger is null)
        {
            return Results.NotFound(new { message = "Passenger account not found." });
        }

        return Results.Ok(CreateProfileDto(passenger));
    }

    public static async Task<IResult> UpdatePassengerProfile(
        [FromBody] UpdatePassengerProfileRequest request,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var passengerId))
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return Results.BadRequest(new { message = "Full name is required." });
        }

        if (string.IsNullOrWhiteSpace(request.PhoneNumber) || request.PhoneNumber.Trim().Length < 9)
        {
            return Results.BadRequest(new { message = "A valid phone number (at least 9 digits) is required." });
        }

        string? normalizedEmail = null;
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (!EmailRegex.IsMatch(normalizedEmail))
            {
                return Results.BadRequest(new { message = "Invalid email format." });
            }

            var emailInUse = await db.Passengers.AnyAsync(p => p.Id != passengerId && p.Email.ToLower() == normalizedEmail);
            if (emailInUse)
            {
                return Results.Conflict(new { message = "Email address is already in use by another passenger account." });
            }
        }

        var passenger = await db.Passengers
            .Include(p => p.Tickets)
            .FirstOrDefaultAsync(p => p.Id == passengerId);

        if (passenger is null)
        {
            return Results.NotFound(new { message = "Passenger account not found." });
        }

        passenger.FullName = request.FullName.Trim();
        passenger.PhoneNumber = request.PhoneNumber.Trim();
        if (normalizedEmail != null)
        {
            passenger.Email = normalizedEmail;
        }
        if (request.NicNumber != null)
        {
            passenger.NicNumber = string.IsNullOrWhiteSpace(request.NicNumber) ? null : request.NicNumber.Trim();
        }
        passenger.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return Results.Ok(new
        {
            message = "Passenger profile updated successfully.",
            passenger = CreateProfileDto(passenger)
        });
    }

    public static async Task<IResult> ChangePassengerPassword(
        [FromBody] PassengerChangePasswordRequest request,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var passengerId))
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

        var passenger = await db.Passengers.FirstOrDefaultAsync(p => p.Id == passengerId);
        if (passenger is null)
        {
            return Results.NotFound(new { message = "Passenger account not found." });
        }

        var isValid = BCrypt.Net.BCrypt.Verify(request.CurrentPassword, passenger.PasswordHash);
        if (!isValid)
        {
            return Results.BadRequest(new { message = "Current password is incorrect." });
        }

        passenger.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        passenger.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Password updated successfully." });
    }

    private static PassengerProfileDto CreateProfileDto(Passenger passenger) => new()
    {
        Id = passenger.Id,
        FullName = passenger.FullName,
        Email = passenger.Email,
        PhoneNumber = passenger.PhoneNumber,
        NicNumber = passenger.NicNumber,
        WalletBalance = passenger.WalletBalance,
        TotalTicketsPurchased = passenger.Tickets?.Count ?? 0,
        IsActive = passenger.IsActive,
        CreatedAtUtc = passenger.CreatedAtUtc,
        LastLoginAtUtc = passenger.LastLoginAtUtc
    };
}

