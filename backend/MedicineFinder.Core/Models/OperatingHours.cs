namespace MedicineFinder.Core.Models;

public class OperatingHours
{
    public int HoursId { get; set; }
    public int ProviderId { get; set; }
    public int DayOfWeek { get; set; }
    public TimeOnly? OpenTime { get; set; }
    public TimeOnly? CloseTime { get; set; }
    public bool IsClosed { get; set; }

    // Navigation
    public Provider Provider { get; set; } = null!;
}
