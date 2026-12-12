namespace SmartBus.Application.Features.PassengerTransit.DTOs;

public class JourneyPlanResponseDto
{
    public string OriginQuery { get; set; } = string.Empty;
    public string DestinationQuery { get; set; } = string.Empty;
    public int FoundRoutesCount { get; set; }
    public List<JourneyOptionDto> Options { get; set; } = new();
}

public class JourneyOptionDto
{
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;

    public JourneyStopItemDto OriginStop { get; set; } = new();
    public JourneyStopItemDto DestinationStop { get; set; } = new();

    public int StopsCount { get; set; }
    public List<JourneyStopItemDto> IntermediateStops { get; set; } = new();

    public decimal EstimatedDistanceKm { get; set; }
    public int EstimatedDurationMin { get; set; }
    public decimal EstimatedFareLkr { get; set; }

    public bool IsTransferTrip { get; set; } = false;
    public string? TransferStationName { get; set; }
    public int? TransferWaitMinutes { get; set; }
    public List<JourneyLegDto> Legs { get; set; } = new();

    public List<PassengerActiveBusDto> ActiveBuses { get; set; } = new();
    public List<PassengerScheduledRunDto> NextScheduledRuns { get; set; } = new();
}

public class JourneyLegDto
{
    public int LegNumber { get; set; } = 1;
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public JourneyStopItemDto BoardingStop { get; set; } = new();
    public JourneyStopItemDto AlightingStop { get; set; } = new();
    public int StopsCount { get; set; }
    public decimal DistanceKm { get; set; }
    public int DurationMin { get; set; }
    public decimal FareLkr { get; set; }
    public List<PassengerActiveBusDto> ActiveBuses { get; set; } = new();
}

public class JourneyStopItemDto
{
    public string StopId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SequenceOrder { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
}

public class PassengerActiveBusDto
{
    public string BusId { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string? Model { get; set; }
    public int Capacity { get; set; }

    public int ScheduleId { get; set; }
    public string? DriverName { get; set; }

    public int CurrentStopSequence { get; set; }
    public string? CurrentStopName { get; set; }

    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public double Heading { get; set; }
    public int? LastPingAgoSeconds { get; set; }

    public int CurrentOccupancy { get; set; }
    public decimal OccupancyRate { get; set; }
    public string CrowdLevel { get; set; } = "Low";

    public int? EtaToOriginMin { get; set; }
    public string EtaStatus { get; set; } = "EnRoute"; // AtStation, ArrivingSoon, EnRoute, Departed
    public int RemainingStopsToOrigin { get; set; }
    public string EtaSource { get; set; } = "timetable"; // model, timetable
}

public class PassengerScheduledRunDto
{
    public int ScheduleId { get; set; }
    public TimeSpan DepartureTime { get; set; }
    public TimeSpan ArrivalTime { get; set; }
    public string TripType { get; set; } = "Regular";
    public string Status { get; set; } = "Scheduled";
    public string? BusRegistration { get; set; }
    public string? BusModel { get; set; }
}

