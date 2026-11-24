using MedicineFinder.Core.DTOs.Medicine;

namespace MedicineFinder.Core.Interfaces;

public interface IMedicineService
{
    Task<(List<MedicineDto> Items, int TotalCount)> SearchAsync(MedicineSearchRequest request);
    Task<MedicineDetailDto?> GetByIdAsync(int medicineId);
    Task<List<AlternativeDto>> GetAlternativesAsync(int medicineId);
}
