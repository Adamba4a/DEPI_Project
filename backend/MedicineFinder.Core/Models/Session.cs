namespace MedicineFinder.Core.Models;

public class Session
{
    public int SessionId { get; set; }
    public int PatientId { get; set; }
    public string JwtToken { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    // Navigation
    public Patient Patient { get; set; } = null!;
}
