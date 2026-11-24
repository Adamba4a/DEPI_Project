namespace MedicineFinder.Core.Models;

public class ShortagePrediction
{
    public int ShortageId { get; set; }
    public int MedicineId { get; set; }
    public DateTime? DetectedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? Severity { get; set; }

    // Navigation
    public Medicine Medicine { get; set; } = null!;
}
