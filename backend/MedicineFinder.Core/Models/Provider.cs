namespace MedicineFinder.Core.Models;

public class Provider
{
    public int ProviderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? City { get; set; }
    public string? Address { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool IsClosed { get; set; }

    // Navigation
    public ICollection<OperatingHours> OperatingHours { get; set; } = new List<OperatingHours>();
    public ICollection<Listing> Listings { get; set; } = new List<Listing>();
}
