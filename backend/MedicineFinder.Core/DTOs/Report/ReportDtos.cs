using System.ComponentModel.DataAnnotations;

namespace MedicineFinder.Core.DTOs.Report;

public static class ReportIssueCategories
{
    public static readonly string[] All =
    {
        "Item out of stock",
        "Pharmacy was closed",
        "Price did not match",
        "Reservation not honored",
        "Packaging concern",
        "Other"
    };
}

public record CreateUserReportRequest(
    int? ReservationId,

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "A valid listing is required.")]
    int ListingId,

    [Required(ErrorMessage = "Please select an issue category.")]
    string IssueType,

    string? PhotoUrl = null
);

public record UserReportDto(
    int ReportId,
    int PatientId,
    int? ReservationId,
    int ListingId,
    string MedicineName,
    string PharmacyName,
    string IssueType,
    string? PhotoUrl,
    DateTime ReportedAt
);

public record CreateWaitlistRequest(
    [Required]
    [Range(1, int.MaxValue)]
    int MedicineId,

    int? LocationId = null,
    decimal? Latitude = null,
    decimal? Longitude = null,

    [Range(0.5, 100, ErrorMessage = "Radius must be between 0.5 and 100 miles.")]
    decimal? MaxRadiusMiles = 5
);

public record WaitlistMatchDto(
    int ListingId,
    int MedicineId,
    string MedicineName,
    int ProviderId,
    string PharmacyName,
    string? Address,
    decimal Price,
    decimal? DistanceMiles,
    bool IsOpenNow,
    string ReservationDeepLink
);

public record WaitlistDto(
    int WaitlistId,
    int MedicineId,
    string MedicineName,
    int LocationId,
    decimal Latitude,
    decimal Longitude,
    decimal? MaxRadiusMiles,
    DateTime CreatedAt,
    List<WaitlistMatchDto> Matches
);

public record WaitlistNotificationDto(
    string NotificationId,
    int WaitlistId,
    int MedicineId,
    string MedicineName,
    int ListingId,
    int ProviderId,
    string PharmacyName,
    decimal Price,
    decimal DistanceMiles,
    string Message,
    string ReservationDeepLink,
    DateTime TriggeredAt
);
