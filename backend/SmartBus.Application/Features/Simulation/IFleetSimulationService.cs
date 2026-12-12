using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Simulation.DTOs;

namespace SmartBus.Application.Features.Simulation;

public interface IFleetSimulationService
{
    SimulationStatusDto GetStatus();
    void Start(int intervalSeconds = 3, string scenario = "Normal");
    void Stop();
    void SetScenario(string scenario);
    void SetInterval(int intervalSeconds);
    Task<SimulationTickResultDto> ExecuteTickAsync(IApplicationDbContext db, string? scenarioOverride = null);
    Task<SimulationTickResultDto> ResetFleetAsync(IApplicationDbContext db);
}

