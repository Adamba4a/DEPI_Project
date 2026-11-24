namespace MedicineFinder.Core.Models;

public class IssueReport
{
    public int ReportId { get; set; }
    public int PatientId { get; set; }
    public int? ReservationId { get; set; }
    public bool? Listable { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string? PlainSet { get; set; }
    public DateTime ReportedAt { get; set; }

    // Navigation
    public Patient Patient { get; set; } = null!;
    public Reservation? Reservation { get; set; }
}
