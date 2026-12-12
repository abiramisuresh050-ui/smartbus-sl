using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using SmartBus.Application.Common;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Services;

/// <summary>
/// Gets road paths from an OSRM server (free, no API key) and caches them in memory per stop list.
/// </summary>
public class OsrmRoadPathProvider : IRoadPathProvider
{
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(1);

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(5) };
    private readonly ConcurrentDictionary<string, IReadOnlyList<IReadOnlyList<double[]>>> _cache = new();
    private readonly SemaphoreSlim _oneRequestAtATime = new(1, 1);
    private readonly string _baseUrl;
    private readonly ILogger<OsrmRoadPathProvider> _logger;
    private DateTime _retryAtUtc = DateTime.MinValue;

    public OsrmRoadPathProvider(IConfiguration configuration, ILogger<OsrmRoadPathProvider> logger)
    {
        // Set Routing:OsrmBaseUrl to an empty string to turn road routing off.
        _baseUrl = (configuration["Routing:OsrmBaseUrl"] ?? "https://router.project-osrm.org").TrimEnd('/');
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SmartBusSL-student-project/1.0");
        _logger = logger;
    }

    public async Task<IReadOnlyList<IReadOnlyList<double[]>>> GetSegmentsAsync(IReadOnlyList<Stop> orderedStops)
    {
        if (orderedStops.Count < 2 || _baseUrl.Length == 0) return RoadPaths.Straight(orderedStops);

        var waypoints = string.Join(';', orderedStops.Select(s =>
            string.Create(CultureInfo.InvariantCulture, $"{s.Longitude},{s.Latitude}")));
        if (_cache.TryGetValue(waypoints, out var cached)) return cached;

        await _oneRequestAtATime.WaitAsync();
        try
        {
            if (_cache.TryGetValue(waypoints, out cached)) return cached;
            if (DateTime.UtcNow < _retryAtUtc) return RoadPaths.Straight(orderedStops);

            var json = await _http.GetStringAsync(
                $"{_baseUrl}/route/v1/driving/{waypoints}?overview=false&steps=true&geometries=geojson");
            var segments = ParseSegments(json, orderedStops);
            _cache[waypoints] = segments;
            return segments;
        }
        catch (Exception ex)
        {
            _retryAtUtc = DateTime.UtcNow + RetryAfterFailure;
            _logger.LogWarning("Road routing unavailable, using straight lines: {Message}", ex.Message);
            return RoadPaths.Straight(orderedStops);
        }
        finally
        {
            _oneRequestAtATime.Release();
        }
    }

    // One OSRM "leg" per pair of stops; each leg is the joined geometry of its steps.
    private static IReadOnlyList<IReadOnlyList<double[]>> ParseSegments(string json, IReadOnlyList<Stop> stops)
    {
        using var document = JsonDocument.Parse(json);
        var legs = document.RootElement.GetProperty("routes")[0].GetProperty("legs");

        return legs.EnumerateArray().Select((leg, i) =>
        {
            var points = new List<double[]> { RoadPaths.Point(stops[i]) };
            points.AddRange(leg.GetProperty("steps").EnumerateArray()
                .SelectMany(step => step.GetProperty("geometry").GetProperty("coordinates").EnumerateArray())
                .Select(c => new[] { c[1].GetDouble(), c[0].GetDouble() }));
            points.Add(RoadPaths.Point(stops[i + 1]));
            return (IReadOnlyList<double[]>)points;
        }).ToList();
    }
}
