namespace MedicineFinder.Core.Models;

public class ActiveIngredient
{
    public int IngredientId { get; set; }
    public string? Name { get; set; }

    // Navigation
    public ICollection<Medicine> Medicines { get; set; } = new List<Medicine>();
}
