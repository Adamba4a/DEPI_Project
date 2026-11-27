using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Pharmacy;
using MedicineFinder.Core.Interfaces;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.Infrastructure.Services;

public class PharmacyService : IPharmacyService
{
    private readonly AppDbContext _db;

    public PharmacyService(AppDbContext db) => _db = db;

    public async Task<(List<PharmacyDto> Items, int TotalCount)> SearchAsync(PharmacySearchRequest request)
    {
        var query = _db.Providers
            .Include(p => p.OperatingHours)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.City))
            query = query.Where(p => p.City != null && p.City.ToLower().Contains(request.City.ToLower()));

        if (!string.IsNullOrWhiteSpace(request.Name))
            query = query.Where(p => p.Name.ToLower().Contains(request.Name.ToLower()));

        // Simple bounding-box proximity filter (not Haversine — good enough for MVP)
        if (request.Latitude.HasValue && request.Longitude.HasValue && request.RadiusMiles.HasValue)
        {
            var degreeApprox = request.RadiusMiles.Value / 69m; // ~69 miles per degree
            query = query.Where(p =>
                p.Latitude.HasValue && p.Longitude.HasValue &&
                Math.Abs(p.Latitude.Value - request.Latitude.Value) <= degreeApprox &&
                Math.Abs(p.Longitude.Value - request.Longitude.Value) <= degreeApprox
            );
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(p => p.Name)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(p => new PharmacyDto(
                p.ProviderId, p.Name, p.City, p.Address,
                p.Latitude, p.Longitude,
                p.OperatingHours.Select(h => new OperatingHoursDto(
                    h.DayOfWeek, h.OpenTime.ToString(), h.CloseTime.ToString(), h.IsClosed
                )).ToList()
            ))
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<PharmacyDto?> GetByIdAsync(int providerId)
    {
        var p = await _db.Providers
            .Include(x => x.OperatingHours)
            .FirstOrDefaultAsync(x => x.ProviderId == providerId);

        if (p is null) return null;

        return new PharmacyDto(
            p.ProviderId, p.Name, p.City, p.Address,
            p.Latitude, p.Longitude,
            p.OperatingHours.Select(h => new OperatingHoursDto(
                h.DayOfWeek, h.OpenTime.ToString(), h.CloseTime.ToString(), h.IsClosed
            )).ToList()
        );
    }
}
