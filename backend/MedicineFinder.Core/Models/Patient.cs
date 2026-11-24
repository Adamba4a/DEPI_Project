namespace MedicineFinder.Core.Models;

public class Patient
{
    public int PatientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string? ChronicDiseases { get; set; }

    // Navigation
    public ICollection<Session> Sessions { get; set; } = new List<Session>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<IssueReport> IssueReports { get; set; } = new List<IssueReport>();
    public ICollection<Waitlist> Waitlists { get; set; } = new List<Waitlist>();
    public ICollection<UserLocation> Locations { get; set; } = new List<UserLocation>();
}
