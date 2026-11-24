namespace MedicineFinder.Core.Models;

public class StockHistory
{
    public int StockId { get; set; }
    public int ListingId { get; set; }
    public int Quantity { get; set; }
    public string ChangeType { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; }

    // Navigation
    public Listing Listing { get; set; } = null!;
}
