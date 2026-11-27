namespace MedicineFinder.Core.DTOs.Pharmacy;

public record PharmacyDto(
    int ProviderId,
    string Name,
    string? City,
    string? Address,
    decimal? Latitude,
    decimal? Longitude,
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
    int Page = 1,
    int PageSize = 20
);
