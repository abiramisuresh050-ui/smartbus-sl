using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Infrastructure.Authentication;
using SmartBus.Infrastructure.Data;

namespace SmartBus.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // 1. SQL Server Database Context
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Server=localhost;Database=SmartBusDb;Trusted_Connection=True;TrustServerCertificate=True;";

        services.AddDbContext<SmartBusDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        services.AddScoped<IApplicationDbContext>(provider => 
            provider.GetRequiredService<SmartBusDbContext>());

        // 2. JWT Token Generator
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        // 3. Authentication & Authorization
        var secretKey = configuration["Jwt:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new InvalidOperationException("Configuration value 'Jwt:SecretKey' is missing.");
        }
        var issuer = configuration["Jwt:Issuer"] ?? "SmartBusAPI";
        var audience = configuration["Jwt:Audience"] ?? "SmartBusClient";

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false;
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("RequireAdminRole", policy =>
                policy.RequireRole("Admin"));
            options.AddPolicy("RequireDriverRole", policy =>
                policy.RequireRole("Driver"));
            options.AddPolicy("RequirePassengerRole", policy =>
                policy.RequireRole("Passenger"));
        });

        return services;
    }
}
