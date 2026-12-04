namespace MedicineFinder.Core.Models;

public class Reservation
{
    public int ReservationId { get; set; }
    public int PatientId { get; set; }
    public int ListingId { get; set; }
    public string Status { get; set; } = "Confirmed";
    public DateTime? ReservedAt { get; set; }

    // Navigation
    public Patient Patient { get; set; } = null!;
    public Listing Listing { get; set; } = null!;
    public ICollection<UserReport> UserReports { get; set; } = new List<UserReport>();
}
