using SmartBus.Domain.Entities;

namespace SmartBus.Application.Common;

public static class RoadPaths
{
    public static IReadOnlyList<IReadOnlyList<double[]>> Straight(IReadOnlyList<Stop> stops) =>
        stops.Zip(stops.Skip(1), (a, b) => (IReadOnlyList<double[]>)new[] { Point(a), Point(b) }).ToList();

    public static double[] Point(Stop stop) => new[] { (double)stop.Latitude, (double)stop.Longitude };
}
