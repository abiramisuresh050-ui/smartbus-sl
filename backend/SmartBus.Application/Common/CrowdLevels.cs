namespace SmartBus.Application.Common;

/// <summary>
/// The single crowd-level rule used by every occupancy source.
/// Low under 50% of seating capacity, Moderate from 50%, Crowded from 85%.
/// A level only falls once the rate is 3 points below the boundary (hysteresis), so labels do not flicker.
/// </summary>
public static class CrowdLevels
{
    public const string Low = "Low";
    public const string Moderate = "Moderate";
    public const string Crowded = "Crowded";

    private const decimal ModerateFrom = 50.0m;
    private const decimal CrowdedFrom = 85.0m;
    private const decimal Margin = 3.0m;

    public static string Classify(decimal occupancyRate, string? previousLevel)
    {
        if (previousLevel == Crowded && occupancyRate >= CrowdedFrom - Margin) return Crowded;
        if (occupancyRate >= CrowdedFrom) return Crowded;
        if (occupancyRate >= ModerateFrom) return Moderate;
        if (previousLevel is Moderate or Crowded && occupancyRate >= ModerateFrom - Margin) return Moderate;
        return Low;
    }
}
