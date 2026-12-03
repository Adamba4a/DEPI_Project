using MedicineFinder.Core.Models;

namespace MedicineFinder.Infrastructure.Services;

public record DistanceMetrics(
    decimal DistanceKm,
    decimal DistanceMiles,
    int EstimatedDriveMinutes,
    int EstimatedWalkMinutes
);

public record ClosestLocationResult(
    decimal? Latitude,
    decimal? Longitude,
    DistanceMetrics? Distance
);

public record OpenStatusResult(
    bool IsOpenNow,
    string HoursStatus,
    string TodayHours
);

public record FreshnessResult(
    DateTime? LastObservedAt,
    bool IsStale,
    string FreshnessStatus
);

/// <summary>
/// Pure calculation helpers for Haversine distance across provider_location rows,
/// provider open status (PROVIDER.is_closed), and stock freshness.
/// </summary>
public static class PharmacyEvaluator
{
    private const double EarthRadiusKm = 6371.0;
    private const double KmPerMile = 1.609344;

    public static DistanceMetrics? CalculateDistance(
        decimal? originLat,
        decimal? originLng,
        decimal? destLat,
        decimal? destLng)
    {
        if (!originLat.HasValue || !originLng.HasValue || !destLat.HasValue || !destLng.HasValue)
            return null;

        var lat1 = DegreesToRadians((double)originLat.Value);
        var lon1 = DegreesToRadians((double)originLng.Value);
        var lat2 = DegreesToRadians((double)destLat.Value);
        var lon2 = DegreesToRadians((double)destLng.Value);

        var dLat = lat2 - lat1;
        var dLon = lon2 - lon1;

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        var km = EarthRadiusKm * c;
        var miles = km / KmPerMile;

        var driveMinutes = Math.Max(1, (int)Math.Ceiling((km / 32.0) * 60.0));
        var walkMinutes = Math.Max(1, (int)Math.Ceiling((km / 4.8) * 60.0));

        return new DistanceMetrics(
            Math.Round((decimal)km, 2),
            Math.Round((decimal)miles, 2),
            driveMinutes,
            walkMinutes
        );
    }

    public static ClosestLocationResult CalculateClosestProviderLocation(
        decimal? originLat,
        decimal? originLng,
        IEnumerable<ProviderLocation> locations)
    {
        var validLocations = locations
            .Where(l => l.Latitude.HasValue && l.Longitude.HasValue)
            .ToList();

        if (validLocations.Count == 0)
            return new ClosestLocationResult(null, null, null);

        if (!originLat.HasValue || !originLng.HasValue)
        {
            var first = validLocations[0];
            return new ClosestLocationResult(first.Latitude, first.Longitude, null);
        }

        ClosestLocationResult? best = null;
        foreach (var loc in validLocations)
        {
            var metrics = CalculateDistance(originLat, originLng, loc.Latitude, loc.Longitude);
            if (metrics is null) continue;

            if (best is null || best.Distance is null || metrics.DistanceMiles < best.Distance.DistanceMiles)
            {
                best = new ClosestLocationResult(loc.Latitude, loc.Longitude, metrics);
            }
        }

        return best ?? new ClosestLocationResult(validLocations[0].Latitude, validLocations[0].Longitude, null);
    }

    public static OpenStatusResult EvaluateOpenStatus(
        Provider provider,
        DateTime? _utcNow = null,
        int? _utcOffsetMinutes = null)
    {
        if (provider.IsClosed == true)
            return new OpenStatusResult(false, "Closed", "Closed");

        return new OpenStatusResult(true, "Open Now", "Open");
    }

    public static FreshnessResult EvaluateFreshness(
        IEnumerable<StockHistory> stockHistories,
        DateTime utcNow)
    {
        var lastObservedAt = stockHistories
            .OrderByDescending(s => s.RecordedAt)
            .Select(s => s.RecordedAt)
            .FirstOrDefault();

        if (!lastObservedAt.HasValue)
            return new FreshnessResult(null, true, "Unverified");

        var age = utcNow - DateTime.SpecifyKind(lastObservedAt.Value, DateTimeKind.Utc);
        if (age > TimeSpan.FromDays(7))
            return new FreshnessResult(lastObservedAt, true, "May be outdated");
        if (age > TimeSpan.FromHours(24))
            return new FreshnessResult(lastObservedAt, true, "Unverified");

        return new FreshnessResult(lastObservedAt, false, "Verified");
    }

    private static double DegreesToRadians(double deg) => deg * (Math.PI / 180.0);
}
