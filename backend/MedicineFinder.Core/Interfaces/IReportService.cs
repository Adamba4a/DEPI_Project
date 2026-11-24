using MedicineFinder.Core.DTOs.Report;

namespace MedicineFinder.Core.Interfaces;

public interface IReportService
{
    Task<IssueReportDto> CreateIssueReportAsync(int patientId, CreateIssueReportRequest request);
    Task<List<IssueReportDto>> GetReportsByPatientAsync(int patientId);
}

public interface IWaitlistService
{
    Task<WaitlistDto> AddToWaitlistAsync(int patientId, CreateWaitlistRequest request);
    Task<List<WaitlistDto>> GetWaitlistByPatientAsync(int patientId);
    Task<bool> RemoveFromWaitlistAsync(int patientId, int waitlistId);
}
