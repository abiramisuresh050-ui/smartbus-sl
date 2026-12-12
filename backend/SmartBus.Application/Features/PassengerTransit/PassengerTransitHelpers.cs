using SmartBus.Application.Common.Interfaces;
using SmartBus.Domain.Entities;

namespace SmartBus.Application.Features.PassengerTransit;

public static class PassengerTransitHelpers
{
    private const double EarthRadiusKm = 6371.0;

    /// <summary>
    /// Calculates the great-circle distance between two GPS coordinates in kilometers using the Haversine formula.
    /// </summary>
    public static double CalculateDistanceKm(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
    {
        var dLat = ToRadians((double)(lat2 - lat1));
        var dLon = ToRadians((double)(lon2 - lon1));

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians((double)lat1)) * Math.Cos(ToRadians((double)lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EarthRadiusKm * c;
    }

    /// <summary>
    /// Computes compass heading (bearing in degrees 0-360) from point 1 to point 2.
    /// </summary>
    public static double CalculateHeading(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
    {
        var phi1 = ToRadians((double)lat1);
        var phi2 = ToRadians((double)lat2);
        var deltaLambda = ToRadians((double)(lon2 - lon1));

        var y = Math.Sin(deltaLambda) * Math.Cos(phi2);
        var x = Math.Cos(phi1) * Math.Sin(phi2) -
                Math.Sin(phi1) * Math.Cos(phi2) * Math.Cos(deltaLambda);

        var theta = Math.Atan2(y, x);
        var bearing = (ToDegrees(theta) + 360.0) % 360.0;
        return Math.Round(bearing, 1);
    }

    /// <summary>
    /// Computes public bus fare in LKR based on distance and vehicle category according to standard NTC rate principles.
    /// </summary>
    public static decimal CalculateEstimatedFareLkr(decimal distanceKm, string? vehicleModel = null)
    {
        if (distanceKm <= 0) return 30.00m;

        // Base fare covers up to first 2.5 km
        const decimal baseFare = 30.00m;
        const decimal baseDistanceKm = 2.50m;
        const decimal ratePerAdditionalKm = 12.00m;

        decimal totalFare = baseFare;
        if (distanceKm > baseDistanceKm)
        {
            var extraKm = distanceKm - baseDistanceKm;
            totalFare += extraKm * ratePerAdditionalKm;
        }

        // Apply luxury / AC surcharge if vehicle model indicates AC
        if (!string.IsNullOrWhiteSpace(vehicleModel) &&
            (vehicleModel.Contains("AC", StringComparison.OrdinalIgnoreCase) ||
             vehicleModel.Contains("Luxury", StringComparison.OrdinalIgnoreCase) ||
             vehicleModel.Contains("Express", StringComparison.OrdinalIgnoreCase)))
        {
            totalFare *= 1.35m;
        }

        // Round up to nearest whole rupee
        return Math.Max(30.00m, Math.Ceiling(totalFare));
    }

    /// <summary>
    /// Computes dynamic ETA in minutes and arrival status based on stop sequence progression and live speed.
    /// </summary>
    public static (int? EtaMinutes, string EtaStatus) CalculateDynamicEta(
        int busStopSequence,
        int targetStopSequence,
        int totalStops,
        int routeDurationMin,
        decimal? currentSpeedKmh = null,
        double? distanceRemainingKm = null)
    {
        if (busStopSequence > targetStopSequence)
        {
            return (null, "Departed");
        }

        if (busStopSequence == targetStopSequence)
        {
            return (0, "AtStation");
        }

        var stopsRemaining = targetStopSequence - busStopSequence;
        var safeTotalStops = Math.Max(1, totalStops);

        // Standard sequence progression ETA estimate
        var progressRatio = (double)stopsRemaining / safeTotalStops;
        var estimatedMinutes = (int)Math.Round(progressRatio * Math.Max(routeDurationMin, safeTotalStops * 3));

        // If live speed and direct distance are provided and valid
        if (currentSpeedKmh.HasValue && currentSpeedKmh.Value > 10 && distanceRemainingKm.HasValue && distanceRemainingKm.Value > 0)
        {
            var speedMinutes = (int)Math.Round((distanceRemainingKm.Value / (double)currentSpeedKmh.Value) * 60.0);
            var dwellTimeMinutes = stopsRemaining * 1; // ~1 min dwell per intermediate stop
            var liveSpeedEstimate = speedMinutes + dwellTimeMinutes;

            // Blend 60% live speed estimate + 40% schedule progress estimate
            estimatedMinutes = (int)Math.Round((liveSpeedEstimate * 0.6) + (estimatedMinutes * 0.4));
        }

        estimatedMinutes = Math.Max(1, estimatedMinutes);
        var etaStatus = estimatedMinutes <= 3 ? "ArrivingSoon" : "EnRoute";

        return (estimatedMinutes, etaStatus);
    }

    public const string EtaSourceModel = "model";
    public const string EtaSourceTimetable = "timetable";

    /// <summary>
    /// Same as <see cref="CalculateDynamicEta"/>, but uses the trained ETA model when it covers the route and falls back to
    /// the timetable formula otherwise. The source ("model" or "timetable") says which one produced the number.
    /// </summary>
    public static (int? EtaMinutes, string EtaStatus, string EtaSource) CalculateEta(
        IRouteEtaModel? model,
        string routeId,
        IReadOnlyList<Stop> orderedStops,
        int busStopSequence,
        int targetStopSequence,
        int totalStops,
        int routeDurationMin,
        decimal? currentSpeedKmh,
        double? distanceRemainingKm,
        decimal? busLatitude,
        decimal? busLongitude)
    {
        var formula = CalculateDynamicEta(busStopSequence, targetStopSequence, totalStops, routeDurationMin, currentSpeedKmh, distanceRemainingKm);

        if (model is not null && busStopSequence < targetStopSequence)
        {
            double? modelMinutes = null;
            try
            {
                modelMinutes = model.EstimateMinutes(routeId, orderedStops, busStopSequence, targetStopSequence, DateTime.UtcNow, busLatitude, busLongitude);
            }
            catch
            {
                // a model problem must never break the passenger screens
            }

            if (modelMinutes.HasValue)
            {
                var minutes = Math.Max(1, (int)Math.Round(modelMinutes.Value));
                return (minutes, minutes <= 3 ? "ArrivingSoon" : "EnRoute", EtaSourceModel);
            }
        }

        return (formula.EtaMinutes, formula.EtaStatus, EtaSourceTimetable);
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
    private static double ToDegrees(double radians) => radians * 180.0 / Math.PI;
}

