namespace MedicineFinder.Core.Models;

public class UserLocation
{
    public int LocationId { get; set; }
    public int PatientId { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public DateTime? RecordedAt { get; set; }

    // Navigation
    public Patient Patient { get; set; } = null!;
    public ICollection<Waitlist> Waitlists { get; set; } = new List<Waitlist>();
}
