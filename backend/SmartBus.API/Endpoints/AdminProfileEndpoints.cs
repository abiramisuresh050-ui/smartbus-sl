using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.AdminAuth.DTOs;

namespace SmartBus.API.Endpoints;

public static class AdminProfileEndpoints
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static IEndpointRouteBuilder MapAdminProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/profile")
            .RequireAuthorization("RequireAdminRole")
            .WithTags("Admin Profile & Account Settings");

        group.MapGet("/", GetAdminProfile)
            .WithName("GetAdminFullProfile")
            .WithSummary("Retrieve detailed profile of the authenticated administrator");

        group.MapPut("/", UpdateAdminProfile)
            .WithName("UpdateAdminProfile")
            .WithSummary("Update administrator display name and contact email");

        group.MapPost("/change-password", ChangeAdminPassword)
            .WithName("ChangeAdminPassword")
            .WithSummary("Securely rotate administrator password after verifying current credentials");

        return app;
    }

    public static async Task<IResult> GetAdminProfile(
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var adminId))
        {
            return Results.Unauthorized();
        }

        var admin = await db.Admins
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == adminId);

        if (admin is null)
        {
            return Results.NotFound(new { message = "Administrator account not found." });
        }

        var dto = new AdminProfileDto
        {
            Id = admin.Id,
            Username = admin.Username,
            Email = admin.Email,
            FullName = admin.FullName,
            Role = admin.Role,
            IsActive = admin.IsActive,
            CreatedAtUtc = admin.CreatedAtUtc,
            LastLoginAtUtc = admin.LastLoginAtUtc
        };

        return Results.Ok(dto);
    }

    public static async Task<IResult> UpdateAdminProfile(
        [FromBody] UpdateAdminProfileRequest request,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var adminId))
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return Results.BadRequest(new { message = "Full name is required." });
        }

        if (string.IsNullOrWhiteSpace(request.Email) || !EmailRegex.IsMatch(request.Email))
        {
            return Results.BadRequest(new { message = "A valid email address is required." });
        }

        var admin = await db.Admins.FirstOrDefaultAsync(a => a.Id == adminId);
        if (admin is null)
        {
            return Results.NotFound(new { message = "Administrator account not found." });
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        // Check if email changed and is taken by another admin
        if (!string.Equals(admin.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
        {
            var emailExists = await db.Admins.AnyAsync(a => a.Id != adminId && a.Email.ToLower() == normalizedEmail);
            if (emailExists)
            {
                return Results.Conflict(new { message = "Email address is already in use by another administrator." });
            }
        }

        admin.FullName = request.FullName.Trim();
        admin.Email = normalizedEmail;

        await db.SaveChangesAsync();

        var dto = new AdminProfileDto
        {
            Id = admin.Id,
            Username = admin.Username,
            Email = admin.Email,
            FullName = admin.FullName,
            Role = admin.Role,
            IsActive = admin.IsActive,
            CreatedAtUtc = admin.CreatedAtUtc,
            LastLoginAtUtc = admin.LastLoginAtUtc
        };

        return Results.Ok(new
        {
            message = "Administrator profile updated successfully.",
            admin = dto
        });
    }

    public static async Task<IResult> ChangeAdminPassword(
        [FromBody] AdminChangePasswordRequest request,
        ClaimsPrincipal user,
        IApplicationDbContext db)
    {
        var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(idClaim) || !int.TryParse(idClaim, out var adminId))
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

        var admin = await db.Admins.FirstOrDefaultAsync(a => a.Id == adminId);
        if (admin is null)
        {
            return Results.NotFound(new { message = "Administrator account not found." });
        }

        var isCurrentValid = BCrypt.Net.BCrypt.Verify(request.CurrentPassword, admin.PasswordHash);
        if (!isCurrentValid)
        {
            return Results.BadRequest(new { message = "Current password is incorrect." });
        }

        admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Administrator password changed successfully." });
    }
}

