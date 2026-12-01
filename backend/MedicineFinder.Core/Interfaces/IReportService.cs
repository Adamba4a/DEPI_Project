using MedicineFinder.Core.DTOs.Report;

namespace MedicineFinder.Core.Interfaces;

public interface IUserReportService
{
    Task<UserReportDto> CreateUserReportAsync(int patientId, CreateUserReportRequest request);
    Task<List<UserReportDto>> GetReportsByPatientAsync(int patientId);
}

public interface IWaitlistService
{
    Task<WaitlistDto> AddToWaitlistAsync(int patientId, CreateWaitlistRequest request);
    Task<List<WaitlistDto>> GetWaitlistByPatientAsync(int patientId);
    Task<bool> RemoveFromWaitlistAsync(int patientId, int waitlistId);
    Task<List<WaitlistNotificationDto>> CheckNotificationsForPatientAsync(int patientId);
    Task<int> ScanAllWaitlistsAndNotifyAsync();
}
