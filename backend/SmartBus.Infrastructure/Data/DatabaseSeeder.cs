using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartBus.Domain.Entities;

namespace SmartBus.Infrastructure.Data;

public static class DatabaseSeeder
{
    /// <summary>
    /// Applies database migrations and seeds initial required operational data (Admin, Route, Buses, Drivers).
    /// </summary>
    public static async Task SeedAdminAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeeder");

        try
        {
            var context = services.GetRequiredService<SmartBusDbContext>();
            var configuration = services.GetRequiredService<IConfiguration>();

            // Apply EF Core database migrations
            if (context.Database.IsRelational())
            {
                logger.LogInformation("Verifying connection to SQL Server database...");
                var canConnect = await context.Database.CanConnectAsync();
                if (!canConnect)
                {
                    // Either SQL Server is not running, or it is running but SmartBusDb does not exist yet
                    // (a fresh install). Applying migrations creates the database when the server is reachable.
                    logger.LogInformation("Database not reachable yet; trying to create it and apply migrations...");
                }

                logger.LogInformation("Checking and applying EF Core database migrations...");
                try
                {
                    await context.Database.MigrateAsync();
                }
                catch (Exception ex) when (!canConnect)
                {
                    logger.LogError(
                        "Cannot connect to SQL Server on localhost:1433.\n" +
                        "Please start the SQL Server service and check the connection string:\n" +
                        "   Windows: services.msc -> 'SQL Server (SQLEXPRESS)' -> Start\n" +
                        "   Linux:   sudo systemctl start mssql-server\n" +
                        "   Set ConnectionStrings__DefaultConnection if your server name or login differs (see README).\n" +
                        "Detail: {Message}",
                        ex.Message
                    );
                    return;
                }
            }
            else
            {
                await context.Database.EnsureCreatedAsync();
            }

            // 1. Seed Admin
            var adminExists = await context.Admins.AnyAsync();
            if (!adminExists)
            {
                logger.LogInformation("No administrator found in database. Initializing default admin user...");

                var username = configuration["AdminSeed:Username"] ?? "admin";
                var email = configuration["AdminSeed:Email"] ?? "admin@smartbus.lk";
                var rawPassword = configuration["AdminSeed:Password"] ?? "Admin@1234!";
                var fullName = configuration["AdminSeed:FullName"] ?? "System Administrator";

                var passwordHash = BCrypt.Net.BCrypt.HashPassword(rawPassword);

                var defaultAdmin = new Admin
                {
                    Username = username,
                    Email = email,
                    PasswordHash = passwordHash,
                    FullName = fullName,
                    Role = "Admin",
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow
                };

                await context.Admins.AddAsync(defaultAdmin);
                await context.SaveChangesAsync();

                logger.LogInformation("Default administrator successfully seeded! Username: '{Username}'", username);
            }

            // 2. Seed Route 750 (if missing)
            var routeExists = await context.Routes.AnyAsync(r => r.RouteId == "ROUTE-750");
            if (!routeExists)
            {
                var route750 = new Route
                {
                    RouteId = "ROUTE-750",
                    RouteNumber = "750",
                    Origin = "Colombo Fort",
                    Destination = "Athurugiriya",
                    TotalDistanceKm = 21.50m,
                    EstimatedDurationMin = 65,
                    CreatedAtUtc = DateTime.UtcNow
                };
                await context.Routes.AddAsync(route750);
                await context.SaveChangesAsync();
            }

            // 3. Seed Buses (if missing)
            var bus1Exists = await context.Buses.AnyAsync(b => b.BusId == "BUS-750-01");
            if (!bus1Exists)
            {
                await context.Buses.AddRangeAsync(
                    new Bus
                    {
                        BusId = "BUS-750-01",
                        RegistrationNumber = "ND-4521",
                        Model = "Ashok Leyland Viking",
                        Capacity = 54,
                        IsActive = true,
                        CurrentRouteId = "ROUTE-750",
                        CreatedAtUtc = DateTime.UtcNow
                    },
                    new Bus
                    {
                        BusId = "BUS-750-02",
                        RegistrationNumber = "WP-8932",
                        Model = "Tata Marcopolo",
                        Capacity = 54,
                        IsActive = true,
                        CurrentRouteId = "ROUTE-750",
                        CreatedAtUtc = DateTime.UtcNow
                    }
                );
                await context.SaveChangesAsync();
            }

            // 4. Seed Initial Drivers (if missing)
            var driversExist = await context.Drivers.AnyAsync();
            var defaultDriverPasswordHash = BCrypt.Net.BCrypt.HashPassword("Driver@123");

            if (!driversExist)
            {
                logger.LogInformation("No drivers found in database. Initializing sample fleet drivers...");

                await context.Drivers.AddRangeAsync(
                    new Driver
                    {
                        DriverNumber = "DRV-750-01",
                        FullName = "Kamal Silva",
                        NicNumber = "198214502391",
                        LicenseNumber = "B3456789",
                        ContactNumber = "+94771234567",
                        Email = "kamal.silva@smartbus.lk",
                        PasswordHash = defaultDriverPasswordHash,
                        MustChangePassword = false,
                        IsActive = true,
                        AssignedBusId = "BUS-750-01",
                        CreatedAtUtc = DateTime.UtcNow
                    },
                    new Driver
                    {
                        DriverNumber = "DRV-750-02",
                        FullName = "Nimal Fernando",
                        NicNumber = "198829304122",
                        LicenseNumber = "B9876543",
                        ContactNumber = "+94719876543",
                        Email = "nimal.fernando@smartbus.lk",
                        PasswordHash = defaultDriverPasswordHash,
                        MustChangePassword = false,
                        IsActive = true,
                        AssignedBusId = "BUS-750-02",
                        CreatedAtUtc = DateTime.UtcNow
                    }
                );
                await context.SaveChangesAsync();
                logger.LogInformation("Initial Route 750 fleet drivers seeded successfully with default credentials ('Driver@123').");
            }
            else
            {
                // Ensure existing drivers have a password hash populated
                var driversWithoutPassword = await context.Drivers.Where(d => string.IsNullOrEmpty(d.PasswordHash)).ToListAsync();
                if (driversWithoutPassword.Count > 0)
                {
                    foreach (var d in driversWithoutPassword)
                    {
                        d.PasswordHash = defaultDriverPasswordHash;
                    }
                    await context.SaveChangesAsync();
                    logger.LogInformation("Updated {Count} existing drivers with default credentials.", driversWithoutPassword.Count);
                }
            }

            // 5. Seed Initial Sample Passenger (if missing)
            var passengerExists = await context.Passengers.AnyAsync(p => p.Email == "abiramisuresh050@gmail.com");
            if (!passengerExists)
            {
                var samplePassenger = new Passenger
                {
                    FullName = "Abirami Suresh",
                    Email = "abiramisuresh050@gmail.com",
                    PhoneNumber = "+94741045032",
                    NicNumber = "199512345678",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Passenger@123"),
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow
                };
                await context.Passengers.AddAsync(samplePassenger);
                await context.SaveChangesAsync();
                logger.LogInformation("Sample registered passenger seeded successfully.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(
                "Database Initialization / Seeding Failed: Could not connect to SQL Server.\n" +
                "Tip: Ensure the MSSQL service is running (e.g. 'sudo systemctl start mssql-server') and check connection settings.\n" +
                "Detail: {Message}",
                ex.Message
            );
            throw;
        }
    }
}
