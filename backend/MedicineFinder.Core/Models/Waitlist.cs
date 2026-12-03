namespace MedicineFinder.Core.Models;

public class Waitlist
{
    public int WaitlistId { get; set; }
    public int PatientId { get; set; }
    public int MedicineId { get; set; }
    public int LocationId { get; set; }
    public decimal? MaxRadiusMiles { get; set; }
    public DateTime? CreatedAt { get; set; }

    // Navigation
    public Patient Patient { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public UserLocation Location { get; set; } = null!;
}
