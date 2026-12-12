namespace SmartBus.Application.Features.PassengerTransit.DTOs;

public class PassengerBusLiveDetailDto
{
    public string BusId { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string? Model { get; set; }
    public int Capacity { get; set; }

    public int? ScheduleId { get; set; }
    public string? DriverName { get; set; }

    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;

    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public double Heading { get; set; }
    public int? LastPingAgoSeconds { get; set; }

    public int CurrentOccupancy { get; set; }
    public decimal OccupancyRate { get; set; }
    public string CrowdLevel { get; set; } = "Low";

    public int CurrentStopSequence { get; set; }
    public string? CurrentStopName { get; set; }
    public string? NextStopName { get; set; }

    public List<PassengerCorridorStopEtaDto> StopProgression { get; set; } = new();
}

public class PassengerCorridorStopEtaDto
{
    public string StopId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SequenceOrder { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string Status { get; set; } = "Upcoming"; // Passed, Current, Upcoming
    public int? EstimatedEtaMinutes { get; set; }
    public string EtaSource { get; set; } = "timetable"; // model, timetable
    public double? DistanceFromBusKm { get; set; }
}

public class PassengerCorridorMapDto
{
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public decimal TotalDistanceKm { get; set; }
    public int EstimatedDurationMin { get; set; }

    public List<JourneyStopItemDto> Stops { get; set; } = new();
    public List<PassengerActiveBusDto> ActiveBuses { get; set; } = new();
    /// <summary>Road geometry through the stops as [latitude, longitude] points.</summary>
    public List<double[]> Path { get; set; } = new();
}

