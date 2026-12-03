namespace MedicineFinder.Core.Models;

public class ProviderLocation
{
    public int LocationId { get; set; }
    public int? ProviderId { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }

    // Navigation
    public Provider? Provider { get; set; }
}
