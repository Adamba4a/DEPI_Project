namespace MedicineFinder.Core.Interfaces;

public interface IFileStorageService
{
    Task<string> SaveReportPhotoAsync(Stream content, string originalFileName, CancellationToken cancellationToken = default);
}
