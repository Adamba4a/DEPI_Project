namespace MedicineFinder.Core.DTOs.Medicine;

public record MedicineDto(
    int MedicineId,
    string Name,
    string? BrandName,
    string? DosageStrength,
    string? Route,
    string? DosageForm,
    string? IngredientName,
    decimal? LowestPrice = null,
    int AvailableProviderCount = 0
);

public record MedicineSuggestionDto(
    int MedicineId,
    string Name,
    string? BrandName,
    string? IngredientName,
    string? DosageStrength,
    string? DosageForm,
    decimal? LowestPrice,
    int AvailableProviderCount,
    string MatchType
);

public record MedicineSearchRequest(
    string? Query = null,
    string? DosageForm = null,
    string? Route = null,
    int Page = 1,
    int PageSize = 20
);

public record MedicineDetailDto(
    int MedicineId,
    string Name,
    string? BrandName,
    string? DosageStrength,
    string? Route,
    string? DosageForm,
    string? IngredientName,
    List<AlternativeDto> Alternatives,
    List<ListingDto> Listings
);

public record AlternativeDto(
    int MedicineId,
    string Name,
    string? BrandName,
    string? DosageStrength,
    string? Route = null,
    string? DosageForm = null,
    string? IngredientName = null,
    decimal? LowestPrice = null,
    int AvailableProviderCount = 0,
    decimal? ClosestDistanceMiles = null,
    string? ClosestPharmacyName = null,
    int? ClosestListingId = null
);

public record ListingDto(
    int ListingId,
    decimal Price,
    int StockQuantity,
    ProviderSummaryDto Provider,
    bool IsAvailable,
    DateTime? LastObservedAt = null,
    bool IsStale = false,
    string FreshnessStatus = "Verified"
);

public record ProviderSummaryDto(
    int ProviderId,
    string Name,
    string? City,
    string? Address,
    decimal? Latitude,
    decimal? Longitude,
    bool IsOpenNow = false,
    string HoursStatus = "Closed",
    string TodayHours = "Hours unavailable",
    decimal? DistanceMiles = null,
    decimal? DistanceKm = null,
    int? EstimatedDriveMinutes = null,
    int? EstimatedWalkMinutes = null
);
