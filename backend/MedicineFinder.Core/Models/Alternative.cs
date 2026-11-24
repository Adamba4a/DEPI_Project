namespace MedicineFinder.Core.Models;

public class Alternative
{
    public int AlternativeId { get; set; }
    public int MedicineId { get; set; }
    public int AltMedicineId { get; set; }

    // Navigation
    public Medicine Medicine { get; set; } = null!;
    public Medicine AltMedicine { get; set; } = null!;
}
