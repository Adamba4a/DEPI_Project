using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Medicine;
using MedicineFinder.Core.Interfaces;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.Infrastructure.Services;

public class MedicineService : IMedicineService
{
    private readonly AppDbContext _db;

    public MedicineService(AppDbContext db) => _db = db;

    public async Task<(List<MedicineDto> Items, int TotalCount)> SearchAsync(MedicineSearchRequest request)
    {
        var query = _db.Medicines
            .Include(m => m.Ingredient)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var q = request.Query.ToLower();
            query = query.Where(m =>
                m.Name.ToLower().Contains(q) ||
                (m.BrandName != null && m.BrandName.ToLower().Contains(q)) ||
                (m.Ingredient != null && m.Ingredient.Name.ToLower().Contains(q))
            );
        }

        if (!string.IsNullOrWhiteSpace(request.DosageForm))
            query = query.Where(m => m.DosageForm == request.DosageForm);

        if (!string.IsNullOrWhiteSpace(request.Route))
            query = query.Where(m => m.Route == request.Route);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(m => m.Name)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(m => new MedicineDto(
                m.MedicineId, m.Name, m.BrandName,
                m.DosageStrength, m.Route, m.DosageForm,
                m.Ingredient != null ? m.Ingredient.Name : null
            ))
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<MedicineDetailDto?> GetByIdAsync(int medicineId)
    {
        var m = await _db.Medicines
            .Include(x => x.Ingredient)
            .Include(x => x.AlternativesAsSource).ThenInclude(a => a.AltMedicine)
            .Include(x => x.Listings).ThenInclude(l => l.Provider)
            .Include(x => x.Listings).ThenInclude(l => l.AvailabilityObservations)
            .FirstOrDefaultAsync(x => x.MedicineId == medicineId);

        if (m is null) return null;

        return new MedicineDetailDto(
            m.MedicineId, m.Name, m.BrandName,
            m.DosageStrength, m.Route, m.DosageForm,
            m.Ingredient?.Name,
            m.AlternativesAsSource.Select(a => new AlternativeDto(
                a.AltMedicine.MedicineId, a.AltMedicine.Name,
                a.AltMedicine.BrandName, a.AltMedicine.DosageStrength
            )).ToList(),
            m.Listings.Select(l => new ListingDto(
                l.ListingId, l.Price,
                new ProviderSummaryDto(
                    l.Provider.ProviderId, l.Provider.Name,
                    l.Provider.City, l.Provider.Address,
                    l.Provider.Latitude, l.Provider.Longitude
                ),
                l.AvailabilityObservations
                    .OrderByDescending(a => a.ObservedAt)
                    .Select(a => (bool?)a.IsAvailable)
                    .FirstOrDefault()
            )).ToList()
        );
    }

    public async Task<List<AlternativeDto>> GetAlternativesAsync(int medicineId)
    {
        return await _db.Alternatives
            .Where(a => a.MedicineId == medicineId)
            .Include(a => a.AltMedicine)
            .Select(a => new AlternativeDto(
                a.AltMedicine.MedicineId, a.AltMedicine.Name,
                a.AltMedicine.BrandName, a.AltMedicine.DosageStrength
            ))
            .ToListAsync();
    }
}
