using MedicineFinder.Core.DTOs.Auth;

namespace MedicineFinder.Core.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<PatientProfileDto?> GetProfileAsync(int patientId);
    Task LogoutAsync(int patientId, string jwtToken);
}
