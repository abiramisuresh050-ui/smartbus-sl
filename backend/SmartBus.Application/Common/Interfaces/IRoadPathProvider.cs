using SmartBus.Domain.Entities;

namespace SmartBus.Application.Common.Interfaces;

public interface IRoadPathProvider
{
    /// <summary>
    /// Road path between each pair of consecutive stops (stops.Count - 1 segments) as [latitude, longitude] points.
    /// Falls back to straight lines when no road path is available.
    /// </summary>
    Task<IReadOnlyList<IReadOnlyList<double[]>>> GetSegmentsAsync(IReadOnlyList<Stop> orderedStops);
}
