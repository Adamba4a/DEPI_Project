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

    public AuthService(AppDbContext db, JwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (await _db.Patients.AnyAsync(p => p.Username == request.Username))
            throw new InvalidOperationException("Username already taken.");

        var patient = new Patient
        {
            Name = request.Name,
            Username = request.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Age = request.Age,
            ChronicDiseases = request.ChronicDiseases
        };

        _db.Patients.Add(patient);
        await _db.SaveChangesAsync();

        var (token, expiresAt) = _jwt.GenerateToken(patient);

        // Persist session
        _db.Sessions.Add(new Session
        {
            PatientId = patient.PatientId,
            JwtToken = token,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        });
        await _db.SaveChangesAsync();

        return new AuthResponse(patient.PatientId, patient.Username, token, expiresAt);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var patient = await _db.Patients
            .FirstOrDefaultAsync(p => p.Username == request.Username)
            ?? throw new UnauthorizedAccessException("Invalid credentials.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, patient.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        var (token, expiresAt) = _jwt.GenerateToken(patient);

        _db.Sessions.Add(new Session
        {
            PatientId = patient.PatientId,
            JwtToken = token,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        });
        await _db.SaveChangesAsync();

        return new AuthResponse(patient.PatientId, patient.Username, token, expiresAt);
    }
}
