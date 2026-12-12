using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Domain.Entities;

namespace SmartBus.Application.Common;

public static class GpsLocationQueries
{
    /// <summary>Buses whose driver's phone has reported a position within the priority window.</summary>
    public static async Task<HashSet<string>> GetBusesWithLiveDriverGpsAsync(this IApplicationDbContext db)
    {
        var cutoff = DateTime.UtcNow - GpsSource.DriverPriorityWindow;
        var busIds = await db.GpsLocations
            .Where(g => g.Source == GpsSource.Driver && g.RecordedAtUtc >= cutoff)
            .Select(g => g.BusId)
            .Distinct()
            .ToListAsync();

        return busIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
