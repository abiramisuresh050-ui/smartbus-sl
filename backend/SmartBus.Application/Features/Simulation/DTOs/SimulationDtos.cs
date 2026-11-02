namespace SmartBus.Application.Features.Simulation.DTOs;

public class SimulationStatusDto
{
    public bool IsRunning { get; set; }
    public int TickIntervalSeconds { get; set; } = 3;
    public string ActiveScenario { get; set; } = "Normal";
    public int TotalTicksElapsed { get; set; }
    public int TotalPingsGenerated { get; set; }
    public int TotalBoardingEvents { get; set; }
    public DateTime? LastTickAtUtc { get; set; }
    public int BusesSimulatedCount { get; set; }
    public List<SimulatedBusDetailDto> ActiveBuses { get; set; } = new();
}

public class SimulatedBusDetailDto
{
    public string BusId { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public int CurrentOccupancy { get; set; }
    public int Capacity { get; set; }
    public decimal OccupancyRate { get; set; }
    public string CrowdLevel { get; set; } = "Low";
    public string CurrentStation { get; set; } = string.Empty;
    public string NextStation { get; set; } = string.Empty;
    public string Direction { get; set; } = "Forward";
    public string State { get; set; } = "Moving"; // Moving, DwellAtStop, Turnaround, Breakdown
}

public class SimulationControlRequest
{
    public int? IntervalSeconds { get; set; }
    public string? Scenario { get; set; }
}

public class SimulationTickResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TickIndex { get; set; }
    public int BusesUpdated { get; set; }
    public int PingsRecorded { get; set; }
    public int BoardingEvents { get; set; }
    public DateTime TimestampUtc { get; set; }
}

