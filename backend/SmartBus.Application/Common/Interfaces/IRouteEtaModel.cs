using SmartBus.Domain.Entities;

namespace SmartBus.Application.Common.Interfaces;

/// <summary>
/// Arrival-time estimates from a model trained on real trip data (see ai-engine/ml/eta).
/// Only the routes it was trained on are covered; for everything else the caller uses the timetable formula.
/// </summary>
public interface IRouteEtaModel
{
    /// <summary>
    /// Minutes for a bus that last reached stop <paramref name="busSeq"/> to reach stop <paramref name="targetSeq"/>,
    /// or null when no model covers this route, direction or stop list.
    /// </summary>
    double? EstimateMinutes(
        string routeId,
        IReadOnlyList<Stop> orderedStops,
        int busSeq,
        int targetSeq,
        DateTime utcNow,
        decimal? busLatitude,
        decimal? busLongitude);
}
