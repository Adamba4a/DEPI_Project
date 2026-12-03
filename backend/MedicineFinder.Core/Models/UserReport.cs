namespace MedicineFinder.Core.Models;

public class UserReport
{
    public int ReportId { get; set; }
    public int PatientId { get; set; }
    public int? ReservationId { get; set; }
    public int ListingId { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public DateTime? ReportedAt { get; set; }

    // Navigation
    public Patient Patient { get; set; } = null!;
    public Reservation? Reservation { get; set; }
    public Listing Listing { get; set; } = null!;
}

