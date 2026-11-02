namespace SmartBus.Application.Features.Analytics.DTOs;

public class AnalyticsOverviewDto
{
    // Passenger KPIs
    public int TotalPassengersToday { get; set; }
    public decimal PassengerGrowthPercent { get; set; }

    // Revenue KPIs
    public decimal TotalRevenueTodayLkr { get; set; }
    public decimal RevenueGrowthPercent { get; set; }

    // Fleet KPIs
    public int TotalBusesCount { get; set; }
    public int ActiveBusesCount { get; set; }
    public decimal FleetUtilizationPercent { get; set; }
    public decimal AverageFleetSpeedKmh { get; set; }
    public decimal AverageFleetOccupancyRate { get; set; }

    // Operational Schedule KPIs
    public int TotalScheduledTripsToday { get; set; }
    public int CompletedTripsToday { get; set; }
    public int ActiveTripsNow { get; set; }
    public int DelayedTripsToday { get; set; }
    public decimal OnTimePerformancePercent { get; set; }

    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
}

public class CorridorCrowdingAnalyticsDto
{
    public List<RouteCrowdMetricDto> RouteMetrics { get; set; } = new();
    public List<StationBottleneckDto> TopStationBottlenecks { get; set; } = new();
    public CrowdDistributionDto CrowdDistribution { get; set; } = new();
}

public class RouteCrowdMetricDto
{
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public decimal TotalDistanceKm { get; set; }
    public int ActiveBusesCount { get; set; }
    public decimal AverageOccupancyRate { get; set; }
    public string CongestionLevel { get; set; } = "Low"; // Low, Moderate, High, Critical
    public int TotalPassengersToday { get; set; }
    public string PeakHourPeriod { get; set; } = "07:00 - 09:00";
}

public class StationBottleneckDto
{
    public string StopId { get; set; } = string.Empty;
    public string StationName { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public int SequenceOrder { get; set; }
    public int TotalBoardings { get; set; }
    public int TotalAlightings { get; set; }
    public decimal AverageDwellCongestion { get; set; }
}

public class CrowdDistributionDto
{
    public int LowCount { get; set; }
    public int ModerateCount { get; set; }
    public int CrowdedCount { get; set; }
    public int FullCount { get; set; }
    public decimal LowPercent { get; set; }
    public decimal ModeratePercent { get; set; }
    public decimal CrowdedPercent { get; set; }
    public decimal FullPercent { get; set; }
}

