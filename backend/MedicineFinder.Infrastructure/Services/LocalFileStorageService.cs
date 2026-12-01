using MedicineFinder.Core.Interfaces;
using Microsoft.Extensions.Hosting;

namespace MedicineFinder.Infrastructure.Services;

/// <summary>
/// Saves uploaded report photos under wwwroot/uploads/reports/.
/// Can be swapped for Azure Blob Storage via IFileStorageService without changing controllers.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private readonly string _webRootPath;

    public LocalFileStorageService(IHostEnvironment env)
    {
        _webRootPath = Path.Combine(env.ContentRootPath, "wwwroot");
    }

    public async Task<string> SaveReportPhotoAsync(
        Stream content,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(originalFileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            throw new ArgumentException("Only .jpg, .jpeg, .png, and .webp images are supported.");

        var uploadDir = Path.Combine(_webRootPath, "uploads", "reports");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadDir, fileName);

        await using var fileStream = new FileStream(fullPath, FileMode.Create);
        await content.CopyToAsync(fileStream, cancellationToken);

        return $"/uploads/reports/{fileName}";
    }
}
