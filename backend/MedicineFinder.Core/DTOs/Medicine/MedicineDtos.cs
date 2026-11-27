namespace MedicineFinder.Core.DTOs.Medicine;

public record MedicineDto(
    int MedicineId,
    string Name,
    string? BrandName,
    string? DosageStrength,
    string? Route,
    string? DosageForm,
    string? IngredientName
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
    string? DosageStrength
);

public record ListingDto(
    int ListingId,
    decimal Price,
    int StockQuantity,
    ProviderSummaryDto Provider,
    bool IsAvailable
);

public record ProviderSummaryDto(
    int ProviderId,
    string Name,
    string? City,
    string? Address,
    decimal? Latitude,
    decimal? Longitude
);
