namespace SmartBus.Application.Features.PassengerTransit.DTOs;

public class PassengerStationArrivalBoardDto
{
    public string StopId { get; set; } = string.Empty;
    public string StationName { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public int TotalUpcomingBuses { get; set; }
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;

    public List<StationArrivalItemDto> Arrivals { get; set; } = new();
}

public class StationArrivalItemDto
{
    public int ScheduleId { get; set; }
    public string RouteId { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;

    public string? BusId { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? BusModel { get; set; }
    public int? Capacity { get; set; }

    public int? CurrentOccupancy { get; set; }
    public string CrowdLevel { get; set; } = "Low";

    public TimeSpan ScheduledArrivalTime { get; set; }
    public int? EstimatedEtaMinutes { get; set; }
    public string EtaDisplay { get; set; } = string.Empty;
    public string EtaSource { get; set; } = "timetable"; // model, timetable

    public bool IsLiveTracked { get; set; }
    public string Status { get; set; } = "Scheduled"; // Arriving, Live, Scheduled, Delayed
}

public class PassengerFavoriteDto
{
    public int Id { get; set; }
    public int PassengerId { get; set; }
    public string Type { get; set; } = "Route";
    public string? RouteId { get; set; }
    public string? RouteNumber { get; set; }
    public string? RouteName { get; set; }
    public string? StopId { get; set; }
    public string? StopName { get; set; }
    public string? CustomLabel { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class CreatePassengerFavoriteRequest
{
    public string Type { get; set; } = "Route"; // "Route" or "Stop"
    public string? RouteId { get; set; }
    public string? StopId { get; set; }
    public string? CustomLabel { get; set; }
}

