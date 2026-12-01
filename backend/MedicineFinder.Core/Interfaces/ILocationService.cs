using MedicineFinder.Core.DTOs.Location;

namespace MedicineFinder.Core.Interfaces;

public interface ILocationService
{
    Task<UserLocationDto> SaveLocationAsync(int patientId, CreateLocationRequest request);
    Task<List<UserLocationDto>> GetByPatientAsync(int patientId);
}
