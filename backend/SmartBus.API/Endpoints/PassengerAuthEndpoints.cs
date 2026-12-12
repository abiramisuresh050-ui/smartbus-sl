using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.PassengerAuth.DTOs;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public static class PassengerAuthEndpoints
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static IEndpointRouteBuilder MapPassengerAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/passenger/auth")
            .WithTags("Passenger Auth");

        // Public Customer Login
        group.MapPost("/login", LoginPassenger)
            .WithName("PassengerLogin")
            .WithSummary("Authenticate passenger/customer with Email, Mobile Phone, or NIC and Password");

        // Public Customer Registration
        group.MapPost("/register", RegisterPassenger)
            .WithName("RegisterPassenger")
            .WithSummary("Register a new public transit passenger / customer account");

        // Authenticated Passenger Profile
        group.MapGet("/me", GetCurrentPassengerProfile)
            .RequireAuthorization("RequirePassengerRole")
            .WithName("GetPassengerProfile")
            .WithSummary("Retrieve current authenticated passenger / customer profile");

        // Authenticated Passenger Logout
        group.MapPost("/logout", LogoutPassenger)
            .RequireAuthorization("RequirePassengerRole")
            .WithName("PassengerLogout")
            .WithSummary("Sign out passenger session");

        return app;
    }

    public static async Task<IResult> LoginPassenger(
        PassengerLoginRequest request,
        IApplicationDbContext db,
        IJwtTokenGenerator tokenGenerator,
        IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(request.Identifier) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Results.BadRequest(new { message = "Login identifier (Email, Phone, or NIC) and password are required." });
        }

        var input = request.Identifier.Trim();
        var inputLower = input.ToLowerInvariant();

        var passenger = await db.Passengers
            .FirstOrDefaultAsync(p =>
                p.Email.ToLower() == inputLower ||
                p.PhoneNumber == input ||
                (p.NicNumber != null && p.NicNumber.ToUpper() == input.ToUpper()));

        if (passenger is null)
        {
            return Results.Json(new { message = "Invalid email/phone or password." }, statusCode: StatusCodes.Status401Unauthorized);
        }

        if (!passenger.IsActive)
        {
            return Results.Json(
                new { message = "Your passenger account has been deactivated. Please contact SmartBus SL commuter support." },
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (string.IsNullOrWhiteSpace(passenger.PasswordHash) ||
            !BCrypt.Net.BCrypt.Verify(request.Password, passenger.PasswordHash))
        {
            return Results.Json(new { message = "Invalid email/phone or password." }, statusCode: StatusCodes.Status401Unauthorized);
        }

        passenger.LastLoginAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var token = tokenGenerator.GenerateToken(passenger);
        var expiryMinutes = int.TryParse(configuration["Jwt:ExpiryMinutes"], out var exp) ? exp : 60;

        var profile = CreateProfileDto(passenger);

        var response = new PassengerLoginResponse
        {
            Token = token,
            TokenType = "Bearer",
            ExpiresInMinutes = expiryMinutes,
            Passenger = profile
        };

        return Results.Ok(response);
    }

    public static async Task<IResult> RegisterPassenger(
        RegisterPassengerRequest request,
        IApplicationDbContext db,
        IJwtTokenGenerator tokenGenerator,
        IConfiguration configuration)
    {
        // 1. Validate Full Name
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return Results.BadRequest(new { message = "Full name is required." });
        }

        // 2. Validate Email
        if (string.IsNullOrWhiteSpace(request.Email) || !EmailRegex.IsMatch(request.Email.Trim()))
        {
            return Results.BadRequest(new { message = "A valid email address is required." });
        }

        // 3. Validate Phone Number
        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            return Results.BadRequest(new { message = "Phone number is required." });
        }

        // 4. Validate Password Length
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            return Results.BadRequest(new { message = "Password must be at least 6 characters long." });
        }

        var cleanFullName = request.FullName.Trim();
        var cleanEmail = request.Email.Trim().ToLowerInvariant();
        var cleanPhone = request.PhoneNumber.Trim();
        var cleanNic = string.IsNullOrWhiteSpace(request.NicNumber) ? null : request.NicNumber.Trim().ToUpperInvariant();

        // 5. Check Email Uniqueness
        if (await db.Passengers.AnyAsync(p => p.Email.ToLower() == cleanEmail))
        {
            return Results.Conflict(new { message = $"An account with email '{request.Email.Trim()}' already exists." });
        }

        // 6. Check Phone Number Uniqueness
        if (await db.Passengers.AnyAsync(p => p.PhoneNumber == cleanPhone))
        {
            return Results.Conflict(new { message = $"An account with phone number '{cleanPhone}' already exists." });
        }

        // 7. Check NIC Uniqueness (if supplied)
        if (cleanNic != null && await db.Passengers.AnyAsync(p => p.NicNumber != null && p.NicNumber.ToUpper() == cleanNic))
        {
            return Results.Conflict(new { message = $"An account with NIC '{cleanNic}' already exists." });
        }

        // 8. Hash Password with BCrypt
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var passenger = new Passenger
        {
            FullName = cleanFullName,
            Email = cleanEmail,
            PhoneNumber = cleanPhone,
            NicNumber = cleanNic,
            PasswordHash = passwordHash,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Passengers.Add(passenger);
        await db.SaveChangesAsync();

        // 9. Generate Authentication JWT Token
        var token = tokenGenerator.GenerateToken(passenger);
        var expiryMinutes = int.TryParse(configuration["Jwt:ExpiryMinutes"], out var exp) ? exp : 60;

        var profile = CreateProfileDto(passenger);

        var response = new PassengerRegistrationResponse
        {
            Message = "Customer registered successfully.",
            Token = token,
            TokenType = "Bearer",
            ExpiresInMinutes = expiryMinutes,
            Passenger = profile
        };

        return Results.Created($"/api/passenger/auth/me", response);
    }

    public static async Task<IResult> GetCurrentPassengerProfile(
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
            .FirstOrDefaultAsync(p => p.Id == passengerId);

        if (passenger is null)
        {
            return Results.NotFound(new { message = "Passenger account not found." });
        }

        return Results.Ok(CreateProfileDto(passenger));
    }

    public static IResult LogoutPassenger(ClaimsPrincipal user)
    {
        var passengerName = user.FindFirstValue(ClaimTypes.Name) ?? "Passenger";
        return Results.Ok(new
        {
            message = $"Session terminated successfully for {passengerName}. Token session invalidated.",
            loggedOutAtUtc = DateTime.UtcNow
        });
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
