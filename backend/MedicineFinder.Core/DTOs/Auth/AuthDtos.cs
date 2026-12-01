using System.ComponentModel.DataAnnotations;

namespace MedicineFinder.Core.DTOs.Auth;

public record RegisterRequest(
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(255, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 255 characters.")]
    string Name,

    [Required(ErrorMessage = "Email or username is required.")]
    [StringLength(255, MinimumLength = 3, ErrorMessage = "Email or username must be between 3 and 255 characters.")]
    string Username,

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    string Password,

    [Required(ErrorMessage = "Age is required.")]
    [Range(1, 130, ErrorMessage = "Age must be between 1 and 130.")]
    int? Age,

    string? ChronicDiseases = null
);

public record LoginRequest(
    [Required(ErrorMessage = "Email or username is required.")]
    string Username,

    [Required(ErrorMessage = "Password is required.")]
    string Password
);

public record AuthResponse(
    int PatientId,
    string Name,
    string Username,
    string Token,
    DateTime ExpiresAt
);

public record PatientProfileDto(
    int PatientId,
    string Name,
    string Username,
    int? Age,
    string? ChronicDiseases
);
