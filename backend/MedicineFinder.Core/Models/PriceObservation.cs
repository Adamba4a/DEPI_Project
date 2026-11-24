namespace MedicineFinder.Core.Models;

public class PriceObservation
{
    public int PriceId { get; set; }
    public int ListingId { get; set; }
    public decimal Price { get; set; }
    public DateTime DateTime { get; set; }

    // Navigation
    public Listing Listing { get; set; } = null!;
}
