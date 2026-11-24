namespace MedicineFinder.Core.DTOs.Auth;

public record RegisterRequest(
    string Name,
    string Username,
    string Password,
    int? Age = null,
    string? ChronicDiseases = null
);

public record LoginRequest(
    string Username,
    string Password
);

public record AuthResponse(
    int PatientId,
    string Username,
    string Token,
    DateTime ExpiresAt
);
