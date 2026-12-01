using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.DTOs.Auth;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Register a new patient account and return an auto-login JWT token.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var result = await _auth.RegisterAsync(request);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>Authenticate an existing patient using username or email and password.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        try
        {
            var result = await _auth.LoginAsync(request);
            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { error = "Invalid credentials provided." });
        }
    }

    /// <summary>Get the currently authenticated patient's profile.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(PatientProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientProfileDto>> GetProfile()
    {
        var patientIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(patientIdClaim, out var patientId))
            return Unauthorized(new { error = "Invalid session token." });

        var profile = await _auth.GetProfileAsync(patientId);
        return profile is null ? NotFound(new { error = "Patient profile not found." }) : Ok(profile);
    }

    /// <summary>Log out the current user and invalidate their persisted session.</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        var patientIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(patientIdClaim, out var patientId))
        {
            var authHeader = Request.Headers.Authorization.ToString();
            var token = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? authHeader["Bearer ".Length..].Trim()
                : string.Empty;

            if (!string.IsNullOrEmpty(token))
            {
                await _auth.LogoutAsync(patientId, token);
            }
        }

        return NoContent();
    }
}
