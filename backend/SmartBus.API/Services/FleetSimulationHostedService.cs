using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Simulation;

namespace SmartBus.API.Services;

public class FleetSimulationHostedService : BackgroundService
{
    private readonly IFleetSimulationService _simulationService;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<FleetSimulationHostedService> _logger;

    public FleetSimulationHostedService(
        IFleetSimulationService simulationService,
        IServiceScopeFactory scopeFactory,
        ILogger<FleetSimulationHostedService> logger)
    {
        _simulationService = simulationService;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("FleetSimulationHostedService initialized.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var status = _simulationService.GetStatus();

            if (status.IsRunning)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
                    await _simulationService.ExecuteTickAsync(db);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred during fleet simulation tick execution.");
                }

                var delaySec = Math.Max(1, status.TickIntervalSeconds);
                await Task.Delay(TimeSpan.FromSeconds(delaySec), stoppingToken);
            }
            else
            {
                // Idle sleep when simulation is paused
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
        }

        _logger.LogInformation("FleetSimulationHostedService stopping.");
    }
}

