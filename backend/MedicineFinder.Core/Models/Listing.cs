namespace MedicineFinder.Core.Models;

public class Listing
{
    public int ListingId { get; set; }
    public int MedicineId { get; set; }
    public decimal Price { get; set; }
    public int ProviderId { get; set; }
    public int StockQuantity { get; set; }
    public bool? IsAvailable { get; set; } = true;

    // Navigation
    public Medicine Medicine { get; set; } = null!;
    public Provider Provider { get; set; } = null!;
    public ICollection<StockHistory> StockHistories { get; set; } = new List<StockHistory>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<UserReport> UserReports { get; set; } = new List<UserReport>();
}
