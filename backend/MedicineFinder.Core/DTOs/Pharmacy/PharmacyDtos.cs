namespace MedicineFinder.Core.DTOs.Pharmacy;

public record PharmacyDto(
    int ProviderId,
    string Name,
    string? City,
    string? Address,
    decimal? Latitude,
    decimal? Longitude,
    bool IsOpenNow,
    string HoursStatus,
    string TodayHours,
    decimal? DistanceMiles,
    decimal? DistanceKm,
    int? EstimatedDriveMinutes,
    int? EstimatedWalkMinutes,
    List<OperatingHoursDto> OperatingHours
);

public record OperatingHoursDto(
    int DayOfWeek,
    string? OpenTime,
    string? CloseTime,
    bool IsClosed
);

public record PharmacySearchRequest(
    string? City = null,
    string? Name = null,
    decimal? Latitude = null,
    decimal? Longitude = null,
    decimal? RadiusMiles = null,
    int? UtcOffsetMinutes = null,
    bool HideClosed = false,
    int Page = 1,
    int PageSize = 20
);

public record PharmacyByMedicineRequest(
    int MedicineId,
    decimal? Latitude = null,
    decimal? Longitude = null,
    int? UtcOffsetMinutes = null,
    bool HideClosed = false,
    string SortBy = "distance"
);

public record PharmacyMedicineListingDto(
    int ListingId,
    int MedicineId,
    string MedicineName,
    decimal Price,
    int StockQuantity,
    bool IsAvailable,
    int ProviderId,
    string PharmacyName,
    string? City,
    string? Address,
    decimal? Latitude,
    decimal? Longitude,
    bool IsOpenNow,
    string HoursStatus,
    string TodayHours,
    decimal? DistanceMiles,
    decimal? DistanceKm,
    int? EstimatedDriveMinutes,
    int? EstimatedWalkMinutes,
    DateTime? LastObservedAt = null,
    bool IsStale = false,
    string FreshnessStatus = "Verified"
);
