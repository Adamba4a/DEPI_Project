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
            .AsNoTracking()
            .Include(p => p.OperatingHours)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.City))
            query = query.Where(p => p.City != null && p.City.ToLower().Contains(request.City.Trim().ToLower()));

        if (!string.IsNullOrWhiteSpace(request.Name))
            query = query.Where(p => p.Name.ToLower().Contains(request.Name.Trim().ToLower()));

        var providers = await query.ToListAsync();
        var utcNow = DateTime.UtcNow;

        var evaluated = providers
            .Select(p =>
            {
                var openStatus = PharmacyEvaluator.EvaluateOpenStatus(p, utcNow, request.UtcOffsetMinutes);
                var distance = PharmacyEvaluator.CalculateDistance(
                    request.Latitude,
                    request.Longitude,
                    p.Latitude,
                    p.Longitude
                );

                return new PharmacyDto(
                    p.ProviderId,
                    p.Name,
                    p.City,
                    p.Address,
                    p.Latitude,
                    p.Longitude,
                    openStatus.IsOpenNow,
                    openStatus.HoursStatus,
                    openStatus.TodayHours,
                    distance?.DistanceMiles,
                    distance?.DistanceKm,
                    distance?.EstimatedDriveMinutes,
                    distance?.EstimatedWalkMinutes,
                    p.OperatingHours
                        .OrderBy(h => h.DayOfWeek)
                        .Select(h => new OperatingHoursDto(
                            h.DayOfWeek,
                            h.OpenTime?.ToString("HH:mm"),
                            h.CloseTime?.ToString("HH:mm"),
                            h.IsClosed
                        ))
                        .ToList()
                );
            })
            .Where(p => !request.HideClosed || p.IsOpenNow)
            .Where(p => !request.RadiusMiles.HasValue || !p.DistanceMiles.HasValue || p.DistanceMiles.Value <= request.RadiusMiles.Value);

        var ordered = (request.Latitude.HasValue && request.Longitude.HasValue
            ? evaluated.OrderBy(p => p.DistanceMiles ?? decimal.MaxValue).ThenBy(p => p.Name)
            : evaluated.OrderBy(p => p.Name))
            .ToList();

        var totalCount = ordered.Count;
        var paged = ordered
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        return (paged, totalCount);
    }

    public async Task<PharmacyDto?> GetByIdAsync(
        int providerId,
        decimal? latitude = null,
        decimal? longitude = null,
        int? utcOffsetMinutes = null)
    {
        var p = await _db.Providers
            .AsNoTracking()
            .Include(x => x.OperatingHours)
            .FirstOrDefaultAsync(x => x.ProviderId == providerId);

        if (p is null) return null;

        var openStatus = PharmacyEvaluator.EvaluateOpenStatus(p, DateTime.UtcNow, utcOffsetMinutes);
        var distance = PharmacyEvaluator.CalculateDistance(latitude, longitude, p.Latitude, p.Longitude);

        return new PharmacyDto(
            p.ProviderId,
            p.Name,
            p.City,
            p.Address,
            p.Latitude,
            p.Longitude,
            openStatus.IsOpenNow,
            openStatus.HoursStatus,
            openStatus.TodayHours,
            distance?.DistanceMiles,
            distance?.DistanceKm,
            distance?.EstimatedDriveMinutes,
            distance?.EstimatedWalkMinutes,
            p.OperatingHours
                .OrderBy(h => h.DayOfWeek)
                .Select(h => new OperatingHoursDto(
                    h.DayOfWeek,
                    h.OpenTime?.ToString("HH:mm"),
                    h.CloseTime?.ToString("HH:mm"),
                    h.IsClosed
                ))
                .ToList()
        );
    }

    public async Task<List<PharmacyMedicineListingDto>> SearchByMedicineAsync(PharmacyByMedicineRequest request)
    {
        var listings = await _db.Listings
            .AsNoTracking()
            .Where(l => l.MedicineId == request.MedicineId)
            .Include(l => l.Medicine)
            .Include(l => l.Provider).ThenInclude(p => p.OperatingHours)
            .Include(l => l.StockHistories)
            .ToListAsync();

        var utcNow = DateTime.UtcNow;

        var items = listings
            .Select(l =>
            {
                var openStatus = PharmacyEvaluator.EvaluateOpenStatus(l.Provider, utcNow, request.UtcOffsetMinutes);
                var freshness = PharmacyEvaluator.EvaluateFreshness(l.StockHistories, utcNow);
                var distance = PharmacyEvaluator.CalculateDistance(
                    request.Latitude,
                    request.Longitude,
                    l.Provider.Latitude,
                    l.Provider.Longitude
                );

                return new PharmacyMedicineListingDto(
                    l.ListingId,
                    l.MedicineId,
                    l.Medicine.Name,
                    l.Price,
                    l.StockQuantity,
                    l.IsAvailable && l.StockQuantity > 0,
                    l.ProviderId,
                    l.Provider.Name,
                    l.Provider.City,
                    l.Provider.Address,
                    l.Provider.Latitude,
                    l.Provider.Longitude,
                    openStatus.IsOpenNow,
                    openStatus.HoursStatus,
                    openStatus.TodayHours,
                    distance?.DistanceMiles,
                    distance?.DistanceKm,
                    distance?.EstimatedDriveMinutes,
                    distance?.EstimatedWalkMinutes,
                    freshness.LastObservedAt,
                    freshness.IsStale,
                    freshness.FreshnessStatus
                );
            })
            .Where(x => !request.HideClosed || x.IsOpenNow);

        return string.Equals(request.SortBy, "price", StringComparison.OrdinalIgnoreCase)
            ? items.OrderBy(x => x.Price).ThenBy(x => x.DistanceMiles ?? decimal.MaxValue).ToList()
            : items.OrderBy(x => x.DistanceMiles ?? decimal.MaxValue).ThenBy(x => x.Price).ToList();
    }
}
