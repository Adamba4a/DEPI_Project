using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MedicineFinder.Core.Models;

namespace MedicineFinder.Infrastructure.Services;

public class JwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config)
    {
        _config = config;
    }

    public (string Token, DateTime ExpiresAt) GenerateToken(Patient patient)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Secret"] ?? "change-me-in-production-32chars!!")
        );
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expiresAt = DateTime.UtcNow.AddMinutes(
            double.Parse(_config["Jwt:ExpiryMinutes"] ?? "60")
        );

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, patient.PatientId.ToString()),
            new Claim(ClaimTypes.Name, patient.Username),
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "MedicineFinder",
            audience: _config["Jwt:Audience"] ?? "MedicineFinder",
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds
        );

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
