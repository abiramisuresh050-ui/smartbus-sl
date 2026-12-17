using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.Simulation.DTOs;
using SmartBus.Domain.Entities;
using Route = SmartBus.Domain.Entities.Route;

namespace SmartBus.Application.Features.Simulation;

public class FleetSimulationService : IFleetSimulationService
{
    private readonly object _lock = new();
    private bool _isRunning = false;
    private int _tickIntervalSeconds = 3;
    private string _activeScenario = "Normal";
    private int _totalTicksElapsed = 0;
    private int _totalPingsGenerated = 0;
    private int _totalBoardingEvents = 0;
    private DateTime? _lastTickAtUtc = null;

    // Internal state tracker per bus
    private readonly Dictionary<string, BusSimulationTrackState> _busStates = new(StringComparer.OrdinalIgnoreCase);

    private readonly IRoadPathProvider? _roadPaths;
    private readonly IEdgeActivityTracker? _edgeActivity;

    public FleetSimulationService(IRoadPathProvider? roadPaths = null, IEdgeActivityTracker? edgeActivity = null)
    {
        _roadPaths = roadPaths;
        _edgeActivity = edgeActivity;
    }

    /// <summary>
    /// Buses that real data is updating right now: the driver's phone (GPS) or the
    /// camera phone (counts or GPS). The simulator never writes over real data.
    /// </summary>
    private async Task<HashSet<string>> GetBusesWithLiveRealDataAsync(IApplicationDbContext db)
    {
        var busIds = await db.GetBusesWithLiveDriverGpsAsync();
        if (_edgeActivity != null) busIds.UnionWith(_edgeActivity.GetActiveBusIds());
        return busIds;
    }

    public SimulationStatusDto GetStatus()
    {
        lock (_lock)
        {
            var activeBusesList = _busStates.Values.Select(b => new SimulatedBusDetailDto
            {
                BusId = b.BusId,
                RegistrationNumber = b.RegistrationNumber,
                RouteId = b.RouteId,
                RouteNumber = b.RouteNumber,
                RouteName = b.RouteName,
                Latitude = b.LastLatitude,
                Longitude = b.LastLongitude,
                SpeedKmh = b.SpeedKmh,
                CurrentOccupancy = b.CurrentOccupancy,
                Capacity = b.Capacity,
                OccupancyRate = b.Capacity > 0 ? Math.Round((decimal)b.CurrentOccupancy / b.Capacity * 100m, 1) : 0m,
                CrowdLevel = b.CrowdLevel,
                CurrentStation = b.CurrentStationName,
                NextStation = b.NextStationName,
                Direction = b.IsReverseDirection ? "Inbound" : "Outbound",
                State = b.State
            }).ToList();

            return new SimulationStatusDto
            {
                IsRunning = _isRunning,
                TickIntervalSeconds = _tickIntervalSeconds,
                ActiveScenario = _activeScenario,
                TotalTicksElapsed = _totalTicksElapsed,
                TotalPingsGenerated = _totalPingsGenerated,
                TotalBoardingEvents = _totalBoardingEvents,
                LastTickAtUtc = _lastTickAtUtc,
                BusesSimulatedCount = _busStates.Count,
                ActiveBuses = activeBusesList
            };
        }
    }

    public void Start(int intervalSeconds = 3, string scenario = "Normal")
    {
        lock (_lock)
        {
            _isRunning = true;
            _tickIntervalSeconds = Math.Clamp(intervalSeconds, 1, 30);
            if (!string.IsNullOrWhiteSpace(scenario))
            {
                _activeScenario = NormalizeScenario(scenario);
            }
        }
    }

    public void Stop()
    {
        lock (_lock)
        {
            _isRunning = false;
        }
    }

    public void SetScenario(string scenario)
    {
        lock (_lock)
        {
            _activeScenario = NormalizeScenario(scenario);
        }
    }

    public void SetInterval(int intervalSeconds)
    {
        lock (_lock)
        {
            _tickIntervalSeconds = Math.Clamp(intervalSeconds, 1, 30);
        }
    }

    public async Task<SimulationTickResultDto> ExecuteTickAsync(IApplicationDbContext db, string? scenarioOverride = null)
    {
        string scenario;
        int interval;
        int currentTick;

        lock (_lock)
        {
            scenario = !string.IsNullOrWhiteSpace(scenarioOverride) ? NormalizeScenario(scenarioOverride) : _activeScenario;
            interval = _tickIntervalSeconds;
            _totalTicksElapsed++;
            currentTick = _totalTicksElapsed;
            _lastTickAtUtc = DateTime.UtcNow;
        }

        var now = DateTime.UtcNow;
        var rnd = new Random();

        // Load active buses with routes and ordered stops
        var buses = await db.Buses
            .Include(b => b.CurrentRoute)
                .ThenInclude(r => r!.Stops)
            .Where(b => b.IsActive && b.CurrentRouteId != null && b.CurrentRoute!.Stops.Any())
            .ToListAsync();

        if (!buses.Any())
        {
            return new SimulationTickResultDto
            {
                Success = true,
                Message = "No active fleet buses assigned to routes with waypoints.",
                TickIndex = currentTick,
                BusesUpdated = 0,
                PingsRecorded = 0,
                BoardingEvents = 0,
                TimestampUtc = now
            };
        }

        var pingsRecorded = 0;
        var boardingEvents = 0;
        var driverTracked = await GetBusesWithLiveRealDataAsync(db);

        foreach (var bus in buses)
        {
            if (driverTracked.Contains(bus.BusId)) continue;

            var stops = bus.CurrentRoute!.Stops.OrderBy(s => s.SequenceOrder).ToList();
            if (stops.Count < 2) continue;

            var segments = _roadPaths is null
                ? RoadPaths.Straight(stops)
                : await _roadPaths.GetSegmentsAsync(stops);

            BusSimulationTrackState state;
            lock (_lock)
            {
                if (!_busStates.TryGetValue(bus.BusId, out state!))
                {
                    // Initialize bus staggered along route stops
                    var initialStopIdx = Math.Abs(bus.BusId.GetHashCode()) % stops.Count;
                    var nextStopIdx = (initialStopIdx + 1) % stops.Count;

                    state = new BusSimulationTrackState
                    {
                        BusId = bus.BusId,
                        RegistrationNumber = bus.RegistrationNumber,
                        RouteId = bus.CurrentRouteId ?? string.Empty,
                        RouteNumber = bus.CurrentRoute.RouteNumber,
                        RouteName = $"{bus.CurrentRoute.Origin} → {bus.CurrentRoute.Destination}",
                        Capacity = bus.Capacity,
                        CurrentStopIndex = initialStopIdx,
                        TargetStopIndex = nextStopIdx,
                        SegmentProgress = 0.0m,
                        IsReverseDirection = false,
                        DwellTicksRemaining = 0,
                        CurrentOccupancy = Math.Max(10, (int)(bus.Capacity * 0.45m)),
                        State = "Moving",
                        LastLatitude = stops[initialStopIdx].Latitude,
                        LastLongitude = stops[initialStopIdx].Longitude,
                        CurrentStationName = stops[initialStopIdx].Name,
                        NextStationName = stops[nextStopIdx].Name,
                        SpeedKmh = 35.0m
                    };
                    _busStates[bus.BusId] = state;
                }
            }

            // Scenario-based speed & crowd parameters
            decimal targetSpeed;
            int boardMin, boardMax, alightMin, alightMax;
            bool isBreakdown = scenario == "BreakdownAlert" && bus.BusId.EndsWith("1");

            switch (scenario)
            {
                case "MorningPeakRush":
                    targetSpeed = (decimal)rnd.Next(20, 32);
                    boardMin = 6; boardMax = 14;
                    alightMin = 1; alightMax = 4;
                    break;
                case "EveningPeakRush":
                    targetSpeed = (decimal)rnd.Next(22, 34);
                    boardMin = 4; boardMax = 10;
                    alightMin = 3; alightMax = 9;
                    break;
                case "SevereCongestion":
                    targetSpeed = (decimal)rnd.Next(8, 16);
                    boardMin = 2; boardMax = 6;
                    alightMin = 1; alightMax = 3;
                    break;
                case "HeavyRain":
                    targetSpeed = (decimal)rnd.Next(16, 26);
                    boardMin = 3; boardMax = 7;
                    alightMin = 2; alightMax = 5;
                    break;
                case "BreakdownAlert":
                    if (isBreakdown)
                    {
                        targetSpeed = 0m;
                        boardMin = 0; boardMax = 0;
                        alightMin = 0; alightMax = 0;
                    }
                    else
                    {
                        targetSpeed = (decimal)rnd.Next(28, 42);
                        boardMin = 2; boardMax = 5;
                        alightMin = 1; alightMax = 4;
                    }
                    break;
                default: // Normal
                    targetSpeed = (decimal)rnd.Next(30, 48);
                    boardMin = 2; boardMax = 6;
                    alightMin = 1; alightMax = 4;
                    break;
            }

            if (isBreakdown)
            {
                state.State = "Breakdown";
                state.SpeedKmh = 0m;
            }
            else if (state.DwellTicksRemaining > 0)
            {
                // Bus is dwelling at a station
                state.DwellTicksRemaining--;
                state.SpeedKmh = 0m;
                state.State = "DwellAtStop";

                // Station passenger exchange
                var inCount = rnd.Next(boardMin, boardMax + 1);
                var outCount = rnd.Next(alightMin, alightMax + 1);

                state.CurrentOccupancy = Math.Clamp(state.CurrentOccupancy + inCount - outCount, 0, state.Capacity);
                var occRate = state.Capacity > 0 ? Math.Round((decimal)state.CurrentOccupancy / state.Capacity * 100m, 1) : 0m;
                state.CrowdLevel = CrowdLevels.Classify(occRate, state.CrowdLevel);

                // Add Occupancy log to database
                db.OccupancyLogs.Add(new OccupancyLog
                {
                    BusId = bus.BusId,
                    CurrentOccupancy = state.CurrentOccupancy,
                    OccupancyRate = occRate,
                    CrowdLevel = state.CrowdLevel,
                    InCount = inCount,
                    OutCount = outCount,
                    RecordedAtUtc = now
                });

                boardingEvents++;
            }
            else
            {
                // Bus is in motion between stops
                state.State = "Moving";
                state.SpeedKmh = targetSpeed;

                // Ensure valid stop indices
                state.CurrentStopIndex = Math.Clamp(state.CurrentStopIndex, 0, stops.Count - 1);
                state.TargetStopIndex = Math.Clamp(state.TargetStopIndex, 0, stops.Count - 1);

                var curStop = stops[state.CurrentStopIndex];
                var tgtStop = stops[state.TargetStopIndex];

                state.CurrentStationName = curStop.Name;
                state.NextStationName = tgtStop.Name;

                // Path to drive for this leg, and its length in meters
                var path = PathBetween(segments, state.CurrentStopIndex, state.TargetStopIndex);
                var distMeters = PathLengthMeters(path);

                // Distance traveled in this tick interval
                var speedMps = (double)targetSpeed * 1000.0 / 3600.0;
                var distTraveledMeters = speedMps * interval;
                var progressDelta = (decimal)(distTraveledMeters / Math.Max(80.0, distMeters));

                state.SegmentProgress += progressDelta;

                if (state.SegmentProgress >= 1.0m)
                {
                    // Bus has reached target station!
                    state.SegmentProgress = 0.0m;
                    state.CurrentStopIndex = state.TargetStopIndex;
                    state.LastLatitude = tgtStop.Latitude;
                    state.LastLongitude = tgtStop.Longitude;
                    state.CurrentStationName = tgtStop.Name;

                    // Check if reached terminus
                    if (!state.IsReverseDirection && state.CurrentStopIndex >= stops.Count - 1)
                    {
                        // Terminus reached: turn around for return trip
                        state.IsReverseDirection = true;
                        state.TargetStopIndex = stops.Count - 2;
                        state.NextStationName = stops[state.TargetStopIndex].Name;
                        state.State = "Turnaround";
                        state.DwellTicksRemaining = 2; // Pause 2 ticks at terminus
                    }
                    else if (state.IsReverseDirection && state.CurrentStopIndex <= 0)
                    {
                        // Origin reached: turn around for outbound trip
                        state.IsReverseDirection = false;
                        state.TargetStopIndex = 1;
                        state.NextStationName = stops[state.TargetStopIndex].Name;
                        state.State = "Turnaround";
                        state.DwellTicksRemaining = 2; // Pause 2 ticks at origin
                    }
                    else
                    {
                        // Intermediate station arrival
                        state.TargetStopIndex = state.IsReverseDirection
                            ? state.CurrentStopIndex - 1
                            : state.CurrentStopIndex + 1;
                        state.NextStationName = stops[state.TargetStopIndex].Name;
                        state.State = "DwellAtStop";
                        state.DwellTicksRemaining = 1;
                    }
                }
                else
                {
                    // Position along the path
                    (state.LastLatitude, state.LastLongitude) =
                        PointAlong(path, distMeters * (double)state.SegmentProgress);
                }
            }

            // Ingest GpsLocation ping
            db.GpsLocations.Add(new GpsLocation
            {
                BusId = bus.BusId,
                Latitude = Math.Round(state.LastLatitude, 6),
                Longitude = Math.Round(state.LastLongitude, 6),
                SpeedKmh = state.SpeedKmh,
                RecordedAtUtc = now,
                Source = GpsSource.Simulator
            });

            pingsRecorded++;
        }

        await db.SaveChangesAsync();

        lock (_lock)
        {
            _totalPingsGenerated += pingsRecorded;
            _totalBoardingEvents += boardingEvents;
        }

        return new SimulationTickResultDto
        {
            Success = true,
            Message = $"Simulation advanced {pingsRecorded} buses ({pingsRecorded} GPS pings, {boardingEvents} passenger stop exchanges).",
            TickIndex = currentTick,
            BusesUpdated = pingsRecorded,
            PingsRecorded = pingsRecorded,
            BoardingEvents = boardingEvents,
            TimestampUtc = now
        };
    }

    public async Task<SimulationTickResultDto> ResetFleetAsync(IApplicationDbContext db)
    {
        var buses = await db.Buses
            .Include(b => b.CurrentRoute)
                .ThenInclude(r => r!.Stops)
            .Where(b => b.IsActive && b.CurrentRouteId != null && b.CurrentRoute!.Stops.Any())
            .ToListAsync();

        var now = DateTime.UtcNow;
        var driverTracked = await GetBusesWithLiveRealDataAsync(db);

        lock (_lock)
        {
            _busStates.Clear();
            _totalTicksElapsed = 0;
            _totalPingsGenerated = 0;
            _totalBoardingEvents = 0;
            _lastTickAtUtc = now;

            foreach (var bus in buses)
            {
                var stops = bus.CurrentRoute!.Stops.OrderBy(s => s.SequenceOrder).ToList();
                if (stops.Count == 0) continue;

                // Stagger buses evenly along route stops
                var initialStopIdx = Math.Abs(bus.BusId.GetHashCode()) % stops.Count;
                var nextStopIdx = (initialStopIdx + 1) % stops.Count;

                var state = new BusSimulationTrackState
                {
                    BusId = bus.BusId,
                    RegistrationNumber = bus.RegistrationNumber,
                    RouteId = bus.CurrentRouteId ?? string.Empty,
                    RouteNumber = bus.CurrentRoute.RouteNumber,
                    RouteName = $"{bus.CurrentRoute.Origin} → {bus.CurrentRoute.Destination}",
                    Capacity = bus.Capacity,
                    CurrentStopIndex = initialStopIdx,
                    TargetStopIndex = nextStopIdx,
                    SegmentProgress = 0.0m,
                    IsReverseDirection = false,
                    DwellTicksRemaining = 0,
                    CurrentOccupancy = Math.Max(12, (int)(bus.Capacity * 0.40m)),
                    State = "Moving",
                    LastLatitude = stops[initialStopIdx].Latitude,
                    LastLongitude = stops[initialStopIdx].Longitude,
                    CurrentStationName = stops[initialStopIdx].Name,
                    NextStationName = stops[nextStopIdx].Name,
                    SpeedKmh = 32.0m
                };

                _busStates[bus.BusId] = state;

                // Add baseline GPS ping (never over a driver's or camera's live data)
                if (driverTracked.Contains(bus.BusId)) continue;

                db.GpsLocations.Add(new GpsLocation
                {
                    BusId = bus.BusId,
                    Latitude = state.LastLatitude,
                    Longitude = state.LastLongitude,
                    SpeedKmh = state.SpeedKmh,
                    RecordedAtUtc = now,
                    Source = GpsSource.Simulator
                });
            }
        }

        await db.SaveChangesAsync();

        return new SimulationTickResultDto
        {
            Success = true,
            Message = $"Fleet simulation reset across {buses.Count} buses with staggered route station origins.",
            TickIndex = 0,
            BusesUpdated = buses.Count,
            PingsRecorded = buses.Count,
            BoardingEvents = 0,
            TimestampUtc = now
        };
    }

    private static string NormalizeScenario(string scenario) => scenario.Trim().ToLowerInvariant() switch
    {
        "morningpeakrush" or "morning-peak" or "peak-morning" => "MorningPeakRush",
        "eveningpeakrush" or "evening-peak" or "peak-evening" => "EveningPeakRush",
        "severecongestion" or "congestion" or "traffic-jam" => "SevereCongestion",
        "heavyrain" or "rain" or "monsoon" => "HeavyRain",
        "breakdownalert" or "breakdown" or "emergency" => "BreakdownAlert",
        _ => "Normal"
    };

    // Joins the segments between two stops, reversed for the return direction.
    private static List<double[]> PathBetween(IReadOnlyList<IReadOnlyList<double[]>> segments, int from, int to)
    {
        var points = segments.Skip(Math.Min(from, to)).Take(Math.Abs(to - from)).SelectMany(s => s).ToList();
        if (from > to) points.Reverse();
        return points;
    }

    private static double PathLengthMeters(IReadOnlyList<double[]> path) =>
        path.Zip(path.Skip(1), (a, b) => CalculateDistanceMeters(a[0], a[1], b[0], b[1])).Sum();

    private static (decimal Latitude, decimal Longitude) PointAlong(IReadOnlyList<double[]> path, double meters)
    {
        for (var i = 1; i < path.Count; i++)
        {
            var (a, b) = (path[i - 1], path[i]);
            var length = CalculateDistanceMeters(a[0], a[1], b[0], b[1]);
            if (meters <= length && length > 0)
            {
                var t = meters / length;
                return ((decimal)(a[0] + (b[0] - a[0]) * t), (decimal)(a[1] + (b[1] - a[1]) * t));
            }
            meters -= length;
        }

        return ((decimal)path[^1][0], (decimal)path[^1][1]);
    }

    private static double CalculateDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double r = 6371000; // Earth radius in meters
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return r * c;
    }

    private class BusSimulationTrackState
    {
        public string BusId { get; set; } = string.Empty;
        public string RegistrationNumber { get; set; } = string.Empty;
        public string RouteId { get; set; } = string.Empty;
        public string RouteNumber { get; set; } = string.Empty;
        public string RouteName { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public int CurrentStopIndex { get; set; }
        public int TargetStopIndex { get; set; }
        public decimal SegmentProgress { get; set; } // 0.0 to 1.0
        public bool IsReverseDirection { get; set; }
        public int DwellTicksRemaining { get; set; }
        public int CurrentOccupancy { get; set; }
        public string CrowdLevel { get; set; } = "Low";
        public string State { get; set; } = "Moving";
        public decimal LastLatitude { get; set; }
        public decimal LastLongitude { get; set; }
        public string CurrentStationName { get; set; } = string.Empty;
        public string NextStationName { get; set; } = string.Empty;
        public decimal SpeedKmh { get; set; }
    }
}

