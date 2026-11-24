namespace MedicineFinder.Core.Models;

public class AvailabilityObservation
{
    public int AvailabilityId { get; set; }
    public int ListingId { get; set; }
    public bool IsAvailable { get; set; }
    public DateTime ObservedAt { get; set; }

    // Navigation
    public Listing Listing { get; set; } = null!;
}
