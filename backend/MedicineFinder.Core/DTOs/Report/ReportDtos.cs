namespace MedicineFinder.Core.DTOs.Report;

public record CreateIssueReportRequest(
    int? ReservationId,
    string IssueType,
    string? PlainSet
);

public record IssueReportDto(
    int ReportId,
    int PatientId,
    int? ReservationId,
    string IssueType,
    string? PlainSet,
    DateTime ReportedAt
);

public record CreateWaitlistRequest(
    int MedicineId,
    int? LocationId = null,
    decimal? MaxRadiusMiles = null
);

public record WaitlistDto(
    int WaitlistId,
    int MedicineId,
    string MedicineName,
    decimal? MaxRadiusMiles,
    DateTime CreatedAt
);
