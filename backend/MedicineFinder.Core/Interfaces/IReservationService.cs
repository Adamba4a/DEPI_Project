using MedicineFinder.Core.DTOs.Reservation;

namespace MedicineFinder.Core.Interfaces;

public interface IReservationService
{
    Task<ReservationDto> CreateAsync(int patientId, CreateReservationRequest request);
    Task<List<ReservationDto>> GetByPatientAsync(int patientId);
    Task<bool> CancelAsync(int patientId, int reservationId);
}
