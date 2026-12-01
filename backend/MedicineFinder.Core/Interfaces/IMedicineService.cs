using MedicineFinder.Core.DTOs.Medicine;

namespace MedicineFinder.Core.Interfaces;

public interface IMedicineService
{
    Task<(List<MedicineDto> Items, int TotalCount)> SearchAsync(MedicineSearchRequest request);
    Task<List<MedicineSuggestionDto>> SuggestAsync(string query, int limit = 10);
    Task<MedicineDetailDto?> GetByIdAsync(
        int medicineId,
        decimal? latitude = null,
        decimal? longitude = null,
        int? utcOffsetMinutes = null,
        bool hideClosed = false,
        string sortBy = "distance",
        decimal? radiusMiles = null);
    Task<List<AlternativeDto>> GetAlternativesAsync(
        int medicineId,
        decimal? latitude = null,
        decimal? longitude = null,
        decimal? radiusMiles = null);
}
