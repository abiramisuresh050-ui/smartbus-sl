using System.Text.Json;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Application.Features.PassengerTransit;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Services;

/// <summary>
/// Reads the ETA lookup tables exported from the trained model (ai-engine/ml/eta/export_table.py), one JSON file per route
/// in the EtaModels folder. No Python is needed at run time. A missing or invalid file only means the timetable formula is used.
/// Set EtaModel:Enabled to false to turn the model off.
/// </summary>
public sealed class EtaTableModel : IRouteEtaModel
{
    private const double SriLankaUtcOffsetHours = 5.5; // no daylight saving

    private sealed class TableFile
    {
        public string RouteId { get; set; } = "";
        public string[] Stops { get; set; } = [];
        public double[] SegmentKm { get; set; } = [];
        public double[][][] Minutes { get; set; } = [];   // [dayOfWeek Monday=0][hour][segment-1]
    }

    private readonly Dictionary<string, TableFile> _tables = new(StringComparer.OrdinalIgnoreCase);

    public EtaTableModel(IConfiguration configuration, IHostEnvironment environment, ILogger<EtaTableModel> logger)
    {
        if (string.Equals(configuration["EtaModel:Enabled"], "false", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("ETA model is turned off (EtaModel:Enabled=false); the timetable formula is used.");
            return;
        }

        var folder = configuration["EtaModel:Folder"] ?? "EtaModels";
        var directory = new[] { Path.Combine(AppContext.BaseDirectory, folder), Path.Combine(environment.ContentRootPath, folder) }
            .FirstOrDefault(Directory.Exists);
        if (directory is null)
        {
            logger.LogWarning("No '{Folder}' folder found; the timetable formula is used for every route.", folder);
            return;
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        foreach (var path in Directory.GetFiles(directory, "*.json"))
        {
            try
            {
                var table = JsonSerializer.Deserialize<TableFile>(File.ReadAllText(path), options);
                if (table is null || !IsValid(table))
                    throw new InvalidDataException("unexpected shape");
                _tables[table.RouteId] = table;
                logger.LogInformation("ETA model loaded for {RouteId} from {File}.", table.RouteId, Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                logger.LogWarning("Skipped ETA table {File}: {Message}", Path.GetFileName(path), ex.Message);
            }
        }
    }

    private static bool IsValid(TableFile t) =>
        t.RouteId.Length > 0 && t.SegmentKm.Length > 0 && t.Stops.Length == t.SegmentKm.Length + 1 &&
        t.Minutes.Length == 7 &&
        t.Minutes.All(day => day.Length == 24 && day.All(hour => hour.Length == t.SegmentKm.Length && hour.All(m => m > 0)));

    public double? EstimateMinutes(string routeId, IReadOnlyList<Stop> orderedStops, int busSeq, int targetSeq,
        DateTime utcNow, decimal? busLatitude, decimal? busLongitude)
    {
        if (!_tables.TryGetValue(routeId, out var table)) return null;
        if (busSeq < 1 || targetSeq <= busSeq || targetSeq > table.Stops.Length) return null;

        // Only when the route in the database is the one the model was trained on, stop for stop
        if (orderedStops.Count != table.Stops.Length) return null;
        for (var i = 0; i < table.Stops.Length; i++)
        {
            if (orderedStops[i].SequenceOrder != i + 1 ||
                !string.Equals(orderedStops[i].Name, table.Stops[i], StringComparison.OrdinalIgnoreCase))
                return null;
        }

        var local = utcNow.AddHours(SriLankaUtcOffsetHours);
        double total = 0;
        for (var segment = busSeq; segment < targetSeq; segment++)
        {
            var dayOfWeek = ((int)local.DayOfWeek + 6) % 7;
            var minutes = table.Minutes[dayOfWeek][local.Hour][segment - 1];

            // The bus is already part-way along its first segment: count only the distance left to the next stop
            if (segment == busSeq && busLatitude.HasValue && busLongitude.HasValue)
            {
                var next = orderedStops[segment]; // stop busSeq + 1
                var left = PassengerTransitHelpers.CalculateDistanceKm(busLatitude.Value, busLongitude.Value, next.Latitude, next.Longitude);
                minutes *= Math.Clamp(left / table.SegmentKm[segment - 1], 0, 1);
            }

            total += minutes;
            local = local.AddMinutes(minutes); // later segments use the time the bus will reach them
        }
        return total;
    }
}
