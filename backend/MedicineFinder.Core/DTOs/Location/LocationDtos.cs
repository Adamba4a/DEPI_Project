using System.ComponentModel.DataAnnotations;

namespace MedicineFinder.Core.DTOs.Location;

public record CreateLocationRequest(
    [Required]
    [Range(-90, 90, ErrorMessage = "Latitude must be between -90 and 90.")]
    decimal Latitude,

    [Required]
    [Range(-180, 180, ErrorMessage = "Longitude must be between -180 and 180.")]
    decimal Longitude
);

public record UserLocationDto(
    int LocationId,
    decimal Latitude,
    decimal Longitude,
    DateTime RecordedAt
);
