using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Domain.Entities;

namespace SmartBus.Infrastructure.Authentication;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly IConfiguration _configuration;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GenerateToken(Admin admin)
    {
        var (key, credentials, issuer, audience, expiryMinutes) = GetTokenSettings();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin.Id.ToString()),
            new(ClaimTypes.Name, admin.Username),
            new(ClaimTypes.Email, admin.Email),
            new(ClaimTypes.Role, admin.Role),
            new(ClaimTypes.GivenName, admin.FullName),
            new("user_type", "Admin"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }

    public string GenerateToken(Driver driver)
    {
        var (key, credentials, issuer, audience, expiryMinutes) = GetTokenSettings();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, driver.Id.ToString()),
            new(ClaimTypes.Name, driver.DriverNumber),
            new(ClaimTypes.Role, "Driver"),
            new(ClaimTypes.GivenName, driver.FullName),
            new("driver_number", driver.DriverNumber),
            new("nic_number", driver.NicNumber),
            new("license_number", driver.LicenseNumber),
            new("contact_number", driver.ContactNumber),
            new("user_type", "Driver"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrWhiteSpace(driver.Email))
        {
            claims.Add(new(ClaimTypes.Email, driver.Email));
        }

        if (!string.IsNullOrWhiteSpace(driver.AssignedBusId))
        {
            claims.Add(new("assigned_bus_id", driver.AssignedBusId));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }

    public string GenerateToken(Passenger passenger)
    {
        var (key, credentials, issuer, audience, expiryMinutes) = GetTokenSettings();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, passenger.Id.ToString()),
            new(ClaimTypes.Email, passenger.Email),
            new(ClaimTypes.Name, passenger.FullName),
            new(ClaimTypes.Role, "Passenger"),
            new("phone_number", passenger.PhoneNumber),
            new("user_type", "Passenger"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrWhiteSpace(passenger.NicNumber))
        {
            claims.Add(new("nic_number", passenger.NicNumber));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }

    private (SymmetricSecurityKey key, SigningCredentials credentials, string issuer, string audience, int expiryMinutes) GetTokenSettings()
    {
        var secretKey = _configuration["Jwt:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new InvalidOperationException("Configuration value 'Jwt:SecretKey' is missing.");
        }
        var issuer = _configuration["Jwt:Issuer"] ?? "SmartBusAPI";
        var audience = _configuration["Jwt:Audience"] ?? "SmartBusClient";
        var expiryMinutesStr = _configuration["Jwt:ExpiryMinutes"] ?? "60";

        if (!int.TryParse(expiryMinutesStr, out var expiryMinutes))
        {
            expiryMinutes = 60;
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        return (key, credentials, issuer, audience, expiryMinutes);
    }
}
