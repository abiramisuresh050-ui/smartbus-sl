using System.Collections.Concurrent;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Domain.Entities;

namespace SmartBus.Application.Common;

/// <summary>
/// In-memory record of the last time each bus's camera phone sent data. Memory is enough:
/// only the last minute matters, and the phone sends again every few seconds.
/// Counts are tracked as well as GPS because indoors the phone often has no GPS lock.
/// </summary>
public class EdgeActivityTracker : IEdgeActivityTracker
{
    private readonly ConcurrentDictionary<string, DateTime> _lastSeenUtc = new(StringComparer.OrdinalIgnoreCase);
    private readonly Func<DateTime> _utcNow;

    public EdgeActivityTracker(Func<DateTime>? utcNow = null)
    {
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
    }

    public void RecordActivity(string busId)
    {
        if (string.IsNullOrWhiteSpace(busId)) return;
        _lastSeenUtc[busId.Trim()] = _utcNow();
    }

    public HashSet<string> GetActiveBusIds()
    {
        // Same window the driver's phone gets
        var cutoff = _utcNow() - GpsSource.DriverPriorityWindow;
        return _lastSeenUtc
            .Where(e => e.Value >= cutoff)
            .Select(e => e.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
