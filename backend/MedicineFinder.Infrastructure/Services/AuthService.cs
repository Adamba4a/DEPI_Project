using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Auth;
using MedicineFinder.Core.Interfaces;
using MedicineFinder.Core.Models;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly JwtService _jwt;
    private readonly IEncryptionService _encryption;

    public AuthService(AppDbContext db, JwtService jwt, IEncryptionService encryption)
    {
        _db = db;
        _jwt = jwt;
        _encryption = encryption;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var normalizedName = request.Name.Trim();
        var normalizedUsername = request.Username.Trim();

        if (await _db.Patients.AnyAsync(p => p.Username.ToLower() == normalizedUsername.ToLower()))
            throw new InvalidOperationException("An account with this email or username already exists.");

        // ChronicDiseases is optional; when provided, encrypt at rest using AES-256-GCM.
        string? encryptedChronicDiseases = string.IsNullOrWhiteSpace(request.ChronicDiseases)
            ? null
            : _encryption.Encrypt(request.ChronicDiseases.Trim());

        var patient = new Patient
        {
            Name = normalizedName,
            Username = normalizedUsername,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Age = request.Age,
            ChronicDiseases = encryptedChronicDiseases
        };

        _db.Patients.Add(patient);
        await _db.SaveChangesAsync();

        var (token, expiresAt) = _jwt.GenerateToken(patient);

        // Persist session for auto-login upon registration
        _db.Sessions.Add(new Session
        {
            PatientId = patient.PatientId,
            JwtToken = token,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        });
        await _db.SaveChangesAsync();

        return new AuthResponse(patient.PatientId, patient.Name, patient.Username, token, expiresAt);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var normalizedInput = request.Username.Trim();

        var patient = await _db.Patients
            .FirstOrDefaultAsync(p => p.Username.ToLower() == normalizedInput.ToLower())
            ?? throw new UnauthorizedAccessException("Invalid credentials provided.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, patient.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials provided.");

        var (token, expiresAt) = _jwt.GenerateToken(patient);

        _db.Sessions.Add(new Session
        {
            PatientId = patient.PatientId,
            JwtToken = token,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        });
        await _db.SaveChangesAsync();

        return new AuthResponse(patient.PatientId, patient.Name, patient.Username, token, expiresAt);
    }

    public async Task<PatientProfileDto?> GetProfileAsync(int patientId)
    {
        var patient = await _db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PatientId == patientId);

        if (patient is null) return null;

        string? decryptedDiseases = null;
        if (!string.IsNullOrWhiteSpace(patient.ChronicDiseases))
        {
            try
            {
                decryptedDiseases = _encryption.Decrypt(patient.ChronicDiseases);
            }
            catch
            {
                // Fallback in case legacy seeded rows are stored unencrypted (e.g., "None", "Type 2 diabetes")
                decryptedDiseases = patient.ChronicDiseases;
            }
        }

        return new PatientProfileDto(
            patient.PatientId,
            patient.Name,
            patient.Username,
            patient.Age,
            decryptedDiseases
        );
    }

    public async Task LogoutAsync(int patientId, string jwtToken)
    {
        var activeSessions = await _db.Sessions
            .Where(s => s.PatientId == patientId && s.JwtToken == jwtToken)
            .ToListAsync();

        if (activeSessions.Count > 0)
        {
            _db.Sessions.RemoveRange(activeSessions);
            await _db.SaveChangesAsync();
        }
    }
}
