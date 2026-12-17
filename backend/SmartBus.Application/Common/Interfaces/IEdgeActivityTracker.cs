namespace SmartBus.Application.Common.Interfaces;

/// <summary>
/// Remembers which buses a real edge device (the camera phone) has sent data for recently,
/// so the fleet simulator leaves those buses alone.
/// </summary>
public interface IEdgeActivityTracker
{
    /// <summary>Notes that an edge device just sent a count or a position for this bus.</summary>
    void RecordActivity(string busId);

    /// <summary>Buses an edge device has sent data for within the priority window.</summary>
    HashSet<string> GetActiveBusIds();
}
