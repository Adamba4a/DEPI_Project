namespace MedicineFinder.Core.DTOs.Report;

public record CreateUserReportRequest(
    int? ReservationId,
    int ListingId,
    string IssueType,
    string? PhotoUrl
);

public record UserReportDto(
    int ReportId,
    int PatientId,
    int? ReservationId,
    int ListingId,
    string IssueType,
    string? PhotoUrl,
    DateTime ReportedAt
);

public record CreateWaitlistRequest(
    int MedicineId,
    int LocationId,
    decimal? MaxRadiusMiles = null
);

public record WaitlistDto(
    int WaitlistId,
    int MedicineId,
    string MedicineName,
    decimal? MaxRadiusMiles,
    DateTime CreatedAt
);
