namespace MedicineFinder.Core.Models;

public class Provider
{
    public int ProviderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool? IsClosed { get; set; }

    // Navigation
    public ICollection<ProviderLocation> Locations { get; set; } = new List<ProviderLocation>();
    public ICollection<Listing> Listings { get; set; } = new List<Listing>();
}
