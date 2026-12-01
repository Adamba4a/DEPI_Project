using MedicineFinder.Core.DTOs.Pharmacy;

namespace MedicineFinder.Core.Interfaces;

public interface IPharmacyService
{
    Task<(List<PharmacyDto> Items, int TotalCount)> SearchAsync(PharmacySearchRequest request);
    Task<PharmacyDto?> GetByIdAsync(int providerId, decimal? latitude = null, decimal? longitude = null, int? utcOffsetMinutes = null);
    Task<List<PharmacyMedicineListingDto>> SearchByMedicineAsync(PharmacyByMedicineRequest request);
}
