using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UploadsController : ControllerBase
{
    private const long MaxBytes = 5 * 1024 * 1024; // 5 MB
    private readonly IFileStorageService _storage;

    public UploadsController(IFileStorageService storage) => _storage = storage;

    /// <summary>Upload an optional evidence photo for a pharmacy accountability report.</summary>
    [HttpPost("report-photo")]
    [RequestSizeLimit(MaxBytes)]
    public async Task<IActionResult> UploadReportPhoto([FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "Please attach a non-empty image file." });

        if (file.Length > MaxBytes)
            return BadRequest(new { error = "Image size must not exceed 5 MB." });

        await using var stream = file.OpenReadStream();
        var photoUrl = await _storage.SaveReportPhotoAsync(stream, file.FileName, cancellationToken);
        return Ok(new { photoUrl });
    }
}
