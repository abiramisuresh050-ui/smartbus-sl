using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartBus.Domain.Entities;

namespace SmartBus.Infrastructure.Data;

/// <summary>
/// Loads bus routes and their stops from a GeoJSON file into the database. Safe to run again:
/// anything that already exists is left alone, nothing is deleted.
///
/// The file holds one LineString per route (feature_type "route") and one Point per stop
/// (feature_type "stop"), plus a top-level "smartbus" block naming the region:
///     "smartbus": { "region": "Jaffna", "region_code": "JAF" }
///
/// Ids are built from the region so they cannot clash with other regions' routes:
/// ROUTE-JAF-750, STOP-JAF750-01, BUS-JAF-750-01. The passenger-facing route number stays the real one.
/// A route may leave out its first stop when it starts where another route in the file starts.
/// A route may carry "distance_km" and "duration_min"; those are used as written. Otherwise the distance is
/// the straight lines between stops x 1.3 and the duration is an estimate (distance at 20 km/h).
/// Two demo buses per route get made-up registration numbers, and each gets a demo driver
/// (DRV-JAF-750-01, password "Driver@123").
///
/// Run from backend/SmartBus.API:
///     dotnet run -- seed-routes                    (Jaffna file)
///     dotnet run -- seed-routes --file other.geojson
///     dotnet run -- seed-routes --dry-run          (no database needed)
///     dotnet run -- seed-routes --update           (also correct distance and duration of existing routes)
/// </summary>
public static class RouteGeoJsonSeeder
{
    public const string Command = "seed-routes";

    private const string DefaultRelativePath = "database/seed/data/jaffna_routes.geojson";
    private const double DetourFactor = 1.3;   // straight line to road distance
    private const double AverageKmh = 20;      // includes stops, like the Colombo and Kandy seeds
    private const int BusesPerRoute = 2;
    private const string DemoDriverPassword = "Driver@123";

    private sealed record StopPlan(string StopId, string Name, double Latitude, double Longitude, int Order);
    private sealed record BusPlan(string BusId, string Registration);
    private sealed record RoutePlan(string RouteId, string Number, string Origin, string Destination,
        double DistanceKm, string DistanceSource, int DurationMin, List<StopPlan> Stops, List<BusPlan> Buses);

    /// <summary>Handles "seed-routes [--file path] [--update] [--dry-run]" and returns the exit code.</summary>
    public static async Task<int> RunCommandAsync(IServiceProvider services, string[] args)
    {
        var update = args.Contains("--update");
        var dryRun = args.Contains("--dry-run");
        var fileIndex = Array.IndexOf(args, "--file");
        var file = fileIndex >= 0 && fileIndex + 1 < args.Length ? args[fileIndex + 1] : FindDefaultFile();

        try
        {
            if (file is null || !File.Exists(file))
                throw new InvalidOperationException($"GeoJSON file not found ({file ?? DefaultRelativePath}). Use --file <path>.");

            var (region, plan) = LoadPlan(file);
            Console.WriteLine($"{region}: {plan.Count} routes, {plan.Sum(r => r.Stops.Count)} stops");
            foreach (var r in plan)
                Console.WriteLine($"  {r.RouteId}  {r.Number}  {r.Origin} -> {r.Destination}  {r.Stops.Count} stops  " +
                                  $"{r.DistanceKm} km ({r.DistanceSource})  ~{r.DurationMin} min");

            if (dryRun)
            {
                Console.WriteLine("Dry run: nothing written.");
                return 0;
            }

            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SmartBusDbContext>();
            await db.Database.MigrateAsync(); // makes sure the tables exist, even if the API never ran
            await WriteAsync(db, plan, update);
            Console.WriteLine("Done.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Route seeding failed: {ex.Message}");
            return 1;
        }
    }

    private static string? FindDefaultFile()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, DefaultRelativePath);
                if (File.Exists(candidate)) return candidate;
            }
        }
        return null;
    }

    private static (string Region, List<RoutePlan> Plan) LoadPlan(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;

        if (!root.TryGetProperty("smartbus", out var region) ||
            !region.TryGetProperty("region_code", out var codeElement) ||
            string.IsNullOrWhiteSpace(codeElement.GetString()))
            throw new InvalidOperationException("The file needs a top-level \"smartbus\": { \"region_code\": \"...\" } block.");

        var code = codeElement.GetString()!;
        var regionName = region.TryGetProperty("region", out var rn) ? rn.GetString() ?? code : code;

        var lines = new List<(string Number, string Title, List<(double Lon, double Lat)> Line, double? Km, int? Minutes)>();
        var stops = new Dictionary<string, SortedDictionary<int, (string Name, double Lon, double Lat)>>();

        foreach (var feature in root.GetProperty("features").EnumerateArray())
        {
            var props = feature.GetProperty("properties");
            var geometry = feature.GetProperty("geometry").GetProperty("coordinates");
            var number = props.GetProperty("route_id").GetString()!;

            switch (props.GetProperty("feature_type").GetString())
            {
                case "route":
                    lines.Add((number, props.GetProperty("name").GetString()!,
                        geometry.EnumerateArray().Select(c => (c[0].GetDouble(), c[1].GetDouble())).ToList(),
                        props.TryGetProperty("distance_km", out var km) && km.ValueKind == JsonValueKind.Number ? km.GetDouble() : null,
                        props.TryGetProperty("duration_min", out var min) && min.ValueKind == JsonValueKind.Number ? min.GetInt32() : null));
                    break;
                case "stop":
                    if (!stops.TryGetValue(number, out var bySeq))
                        stops[number] = bySeq = new SortedDictionary<int, (string, double, double)>();
                    bySeq[props.GetProperty("seq").GetInt32()] =
                        (props.GetProperty("name").GetString()!, geometry[0].GetDouble(), geometry[1].GetDouble());
                    break;
            }
        }

        // Names of first stops, by coordinates, so routes starting at the same place can share them
        static string Key(double lon, double lat) => $"{Math.Round(lon, 5)},{Math.Round(lat, 5)}";
        var origins = stops.Values.Where(s => s.ContainsKey(1))
            .ToDictionary(s => Key(s[1].Lon, s[1].Lat), s => s[1].Name, StringComparer.Ordinal);

        var plan = new List<RoutePlan>();
        foreach (var (number, title, line, givenKm, givenMin) in lines)
        {
            var bySeq = stops.TryGetValue(number, out var existing)
                ? new SortedDictionary<int, (string Name, double Lon, double Lat)>(existing)
                : new SortedDictionary<int, (string Name, double Lon, double Lat)>();

            if (!bySeq.ContainsKey(1))
            {
                if (!origins.TryGetValue(Key(line[0].Lon, line[0].Lat), out var name))
                    throw new InvalidOperationException($"Route {number} has no first stop and no other route starts at {line[0].Lon},{line[0].Lat}.");
                bySeq[1] = (name, line[0].Lon, line[0].Lat);
            }
            if (!bySeq.Keys.SequenceEqual(Enumerable.Range(1, bySeq.Count)))
                throw new InvalidOperationException($"Route {number}: stop numbers [{string.Join(", ", bySeq.Keys)}] are not 1..{bySeq.Count}.");

            var ordered = bySeq.Values.ToList();
            var parts = title.Split(" - ", 2, StringSplitOptions.TrimEntries);
            var origin = parts[0];
            var destination = parts.Length > 1 && parts[1].Length > 0 ? parts[1] : ordered[^1].Name;

            double distance;
            string source;
            if (givenKm is not null)
            {
                distance = givenKm.Value;
                source = "from the file";
            }
            else
            {
                var straight = 0.0;
                for (var i = 1; i < ordered.Count; i++)
                    straight += HaversineKm(ordered[i - 1].Lon, ordered[i - 1].Lat, ordered[i].Lon, ordered[i].Lat);
                distance = straight * DetourFactor;
                source = $"straight lines x {DetourFactor}";
            }
            distance = Math.Round(distance, 2);

            plan.Add(new RoutePlan(
                $"ROUTE-{code}-{number}", number, origin, destination, distance, source,
                givenMin ?? Math.Max(1, (int)Math.Round(distance / AverageKmh * 60)),
                ordered.Select((s, i) => new StopPlan($"STOP-{code}{number}-{i + 1:00}", s.Name,
                    Math.Round(s.Lat, 6), Math.Round(s.Lon, 6), i + 1)).ToList(),
                Enumerable.Range(1, BusesPerRoute)
                    .Select(n => new BusPlan($"BUS-{code}-{number}-{n:00}", $"DEMO-{code[0]}{number}{n}")).ToList()));
        }
        return (regionName, plan);
    }

    private static async Task WriteAsync(SmartBusDbContext db, List<RoutePlan> plan, bool update)
    {
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(DemoDriverPassword);

        // One SaveChanges: all or nothing
        foreach (var r in plan)
        {
            var route = await db.Routes.FirstOrDefaultAsync(x => x.RouteId == r.RouteId);
            if (route is null)
            {
                db.Routes.Add(new Route
                {
                    RouteId = r.RouteId, RouteNumber = r.Number, Origin = r.Origin, Destination = r.Destination,
                    TotalDistanceKm = (decimal)r.DistanceKm, EstimatedDurationMin = r.DurationMin
                });
                Console.WriteLine($"Added {r.RouteId}");
            }
            else if (update)
            {
                route.TotalDistanceKm = (decimal)r.DistanceKm;
                route.EstimatedDurationMin = r.DurationMin;
                Console.WriteLine($"Updated {r.RouteId}: {r.DistanceKm} km, ~{r.DurationMin} min");
            }
            else
            {
                Console.WriteLine($"{r.RouteId} already there, skipped (use --update to correct distance and duration)");
            }

            if (!await db.Stops.AnyAsync(s => s.RouteId == r.RouteId))
            {
                db.Stops.AddRange(r.Stops.Select(s => new Stop
                {
                    StopId = s.StopId, Name = s.Name, Latitude = (decimal)s.Latitude, Longitude = (decimal)s.Longitude,
                    SequenceOrder = s.Order, RouteId = r.RouteId
                }));
                Console.WriteLine($"  added {r.Stops.Count} stops");
            }

            foreach (var b in r.Buses)
            {
                if (!await db.Buses.AnyAsync(x => x.BusId == b.BusId))
                {
                    db.Buses.Add(new Bus { BusId = b.BusId, RegistrationNumber = b.Registration, Capacity = 54, IsActive = true, CurrentRouteId = r.RouteId });
                    Console.WriteLine($"  added {b.BusId}");
                }
                await AddDemoDriverAsync(db, b, passwordHash);
            }
        }
        await db.SaveChangesAsync();
    }

    // Only for a demo bus that has no driver, so an admin's own assignments are never changed
    private static async Task AddDemoDriverAsync(SmartBusDbContext db, BusPlan bus, string passwordHash)
    {
        var suffix = bus.BusId["BUS-".Length..]; // JAF-750-01
        var number = $"DRV-{suffix}";
        if (await db.Drivers.AnyAsync(d => d.DriverNumber == number || d.AssignedBusId == bus.BusId)) return;

        db.Drivers.Add(new Driver
        {
            DriverNumber = number,
            FullName = $"Demo Driver {bus.Registration["DEMO-".Length..]}",
            NicNumber = $"DEMO-{suffix}",
            LicenseNumber = $"DEMO-DL-{suffix}",
            ContactNumber = "0000000000",
            Email = $"driver.{suffix.ToLowerInvariant()}@example.com",
            PasswordHash = passwordHash,
            MustChangePassword = false,
            IsActive = true,
            AssignedBusId = bus.BusId
        });
        Console.WriteLine($"  added driver {number} for {bus.BusId}");
    }

    private static double HaversineKm(double lon1, double lat1, double lon2, double lat2)
    {
        const double earthKm = 6371.0088;
        double Rad(double d) => d * Math.PI / 180;
        var dLat = Rad(lat2 - lat1);
        var dLon = Rad(lon2 - lon1);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * earthKm * Math.Asin(Math.Sqrt(h));
    }
}
