namespace MedicineFinder.Core.Models;

public class Listing
{
    public int ListingId { get; set; }
    public int MedicineId { get; set; }
    public decimal? Price { get; set; }
    public int ProviderId { get; set; }

    // Navigation
    public Medicine Medicine { get; set; } = null!;
    public Provider Provider { get; set; } = null!;
    public ICollection<PriceObservation> PriceObservations { get; set; } = new List<PriceObservation>();
    public ICollection<AvailabilityObservation> AvailabilityObservations { get; set; } = new List<AvailabilityObservation>();
    public ICollection<StockHistory> StockHistories { get; set; } = new List<StockHistory>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
