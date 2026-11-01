using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartBus.Domain.Entities;
using SmartBus.Infrastructure.Data;
using Xunit;

namespace SmartBus.Tests;

public class AdminSeedingTests
{
    private ServiceProvider CreateServiceProvider(string dbName, Dictionary<string, string?>? configOverrides = null)
    {
        var services = new ServiceCollection();

        var configurationData = new Dictionary<string, string?>
        {
            ["AdminSeed:Username"] = "admin",
            ["AdminSeed:Email"] = "admin@smartbus.lk",
            ["AdminSeed:Password"] = "Admin@1234!",
            ["AdminSeed:FullName"] = "System Administrator"
        };

        if (configOverrides != null)
        {
            foreach (var kvp in configOverrides)
            {
                configurationData[kvp.Key] = kvp.Value;
            }
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationData)
            .Build();

        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(b => b.AddConsole());

        services.AddDbContext<SmartBusDbContext>(options =>
            options.UseInMemoryDatabase(dbName));

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task SeedAdminAsync_WhenDatabaseIsEmpty_CreatesAdminSuccessfully()
    {
        // Arrange
        var provider = CreateServiceProvider(Guid.NewGuid().ToString());

        // Act
        await DatabaseSeeder.SeedAdminAsync(provider);

        // Assert
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SmartBusDbContext>();

        var admin = await context.Admins.FirstOrDefaultAsync();

        Assert.NotNull(admin);
        Assert.Equal("admin", admin.Username);
        Assert.Equal("admin@smartbus.lk", admin.Email);
        Assert.Equal("System Administrator", admin.FullName);
        Assert.Equal("Admin", admin.Role);
        Assert.True(admin.IsActive);
        Assert.NotEmpty(admin.PasswordHash);

        // Verify password hash with BCrypt
        var isValid = BCrypt.Net.BCrypt.Verify("Admin@1234!", admin.PasswordHash);
        Assert.True(isValid);
    }

    [Fact]
    public async Task SeedAdminAsync_WhenAdminAlreadyExists_DoesNotDuplicate()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var provider = CreateServiceProvider(dbName);

        // Seed first time
        await DatabaseSeeder.SeedAdminAsync(provider);

        // Act - Call seed again
        await DatabaseSeeder.SeedAdminAsync(provider);

        // Assert
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SmartBusDbContext>();

        var count = await context.Admins.CountAsync();
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task SeedAdminAsync_WithCustomConfig_UsesConfiguredCredentials()
    {
        // Arrange
        var overrides = new Dictionary<string, string?>
        {
            ["AdminSeed:Username"] = "fleet_manager",
            ["AdminSeed:Email"] = "manager@smartbus.lk",
            ["AdminSeed:Password"] = "SuperSecret#2026",
            ["AdminSeed:FullName"] = "Fleet Director"
        };

        var provider = CreateServiceProvider(Guid.NewGuid().ToString(), overrides);

        // Act
        await DatabaseSeeder.SeedAdminAsync(provider);

        // Assert
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SmartBusDbContext>();

        var admin = await context.Admins.FirstOrDefaultAsync(a => a.Username == "fleet_manager");

        Assert.NotNull(admin);
        Assert.Equal("fleet_manager", admin.Username);
        Assert.Equal("manager@smartbus.lk", admin.Email);
        Assert.Equal("Fleet Director", admin.FullName);
        Assert.True(BCrypt.Net.BCrypt.Verify("SuperSecret#2026", admin.PasswordHash));
    }
}

