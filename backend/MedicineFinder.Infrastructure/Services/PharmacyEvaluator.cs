using MedicineFinder.Core.Models;

namespace MedicineFinder.Infrastructure.Services;

public record DistanceMetrics(
    decimal DistanceKm,
    decimal DistanceMiles,
    int EstimatedDriveMinutes,
    int EstimatedWalkMinutes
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
/// Pure calculation helpers for Haversine distance and local operating hours evaluation.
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

        // Urban driving ~32 km/h (~20 mph), walking ~4.8 km/h (~3 mph)
        var driveMinutes = Math.Max(1, (int)Math.Ceiling((km / 32.0) * 60.0));
        var walkMinutes = Math.Max(1, (int)Math.Ceiling((km / 4.8) * 60.0));

        return new DistanceMetrics(
            Math.Round((decimal)km, 2),
            Math.Round((decimal)miles, 2),
            driveMinutes,
            walkMinutes
        );
    }

    public static OpenStatusResult EvaluateOpenStatus(
        Provider provider,
        DateTime utcNow,
        int? utcOffsetMinutes)
    {
        var localNow = utcOffsetMinutes.HasValue
            ? utcNow.AddMinutes(utcOffsetMinutes.Value)
            : DateTime.SpecifyKind(utcNow, DateTimeKind.Utc).ToLocalTime();

        return EvaluateOpenStatusAtLocalTime(provider, localNow);
    }

    public static OpenStatusResult EvaluateOpenStatusAtLocalTime(Provider provider, DateTime localNow)
    {
        if (provider.IsClosed)
            return new OpenStatusResult(false, "Closed", "Temporarily closed");

        // Map .NET DayOfWeek (Sun=0..Sat=6) to schema day_of_week (Mon=1..Fri=5..Sun=7)
        var isoDayOfWeek = localNow.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)localNow.DayOfWeek;
        var todaySchedule = provider.OperatingHours.FirstOrDefault(h => h.DayOfWeek == isoDayOfWeek);

        if (todaySchedule is null)
            return new OpenStatusResult(false, "Closed", "Hours unavailable");

        if (todaySchedule.IsClosed || !todaySchedule.OpenTime.HasValue || !todaySchedule.CloseTime.HasValue)
            return new OpenStatusResult(false, "Closed", "Closed today");

        var open = todaySchedule.OpenTime.Value;
        var close = todaySchedule.CloseTime.Value;
        var nowTime = TimeOnly.FromDateTime(localNow);

        bool isOpen = close >= open
            ? nowTime >= open && nowTime < close
            : nowTime >= open || nowTime < close; // handles overnight hours

        var formattedHours = $"{open:HH:mm} - {close:HH:mm}";
        return new OpenStatusResult(isOpen, isOpen ? "Open Now" : "Closed", formattedHours);
    }

    private static double DegreesToRadians(double deg) => deg * (Math.PI / 180.0);

    /// <summary>
    /// Evaluates listing data freshness against SystemArchitecture.pdf (&gt;24h Unverified)
    /// and UIUX.pdf (&gt;7 days May be outdated).
    /// </summary>
    public static FreshnessResult EvaluateFreshness(
        IEnumerable<StockHistory> stockHistories,
        DateTime utcNow)
    {
        var lastObservedAt = stockHistories
            .OrderByDescending(s => s.RecordedAt)
            .Select(s => (DateTime?)s.RecordedAt)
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
}
