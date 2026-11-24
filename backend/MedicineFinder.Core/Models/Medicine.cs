namespace MedicineFinder.Core.Models;

public class Medicine
{
    public int MedicineId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? BrandName { get; set; }
    public int? IngredientId { get; set; }
    public string? DosageStrength { get; set; }
    public string? Route { get; set; }
    public string? DosageForm { get; set; }

    // Navigation
    public ActiveIngredient? Ingredient { get; set; }
    public ICollection<Listing> Listings { get; set; } = new List<Listing>();
    public ICollection<Alternative> AlternativesAsSource { get; set; } = new List<Alternative>();
    public ICollection<ShortagePrediction> ShortagePredictions { get; set; } = new List<ShortagePrediction>();
    public ICollection<Waitlist> Waitlists { get; set; } = new List<Waitlist>();
}
