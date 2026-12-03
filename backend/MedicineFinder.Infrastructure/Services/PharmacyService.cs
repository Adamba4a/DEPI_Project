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
            .Include(p => p.Locations)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Name))
            query = query.Where(p => p.Name.ToLower().Contains(request.Name.Trim().ToLower()));

        var providers = await query.ToListAsync();
        var utcNow = DateTime.UtcNow;

        var evaluated = providers
            .Select(p =>
            {
                var openStatus = PharmacyEvaluator.EvaluateOpenStatus(p, utcNow, request.UtcOffsetMinutes);
                var locResult = PharmacyEvaluator.CalculateClosestProviderLocation(
                    request.Latitude,
                    request.Longitude,
                    p.Locations
                );

                return new PharmacyDto(
                    p.ProviderId,
                    p.Name,
                    null,
                    null,
                    locResult.Latitude,
                    locResult.Longitude,
                    openStatus.IsOpenNow,
                    openStatus.HoursStatus,
                    openStatus.TodayHours,
                    locResult.Distance?.DistanceMiles,
                    locResult.Distance?.DistanceKm,
                    locResult.Distance?.EstimatedDriveMinutes,
                    locResult.Distance?.EstimatedWalkMinutes,
                    new List<OperatingHoursDto>()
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
            .Include(x => x.Locations)
            .FirstOrDefaultAsync(x => x.ProviderId == providerId);

        if (p is null) return null;

        var openStatus = PharmacyEvaluator.EvaluateOpenStatus(p, DateTime.UtcNow, utcOffsetMinutes);
        var locResult = PharmacyEvaluator.CalculateClosestProviderLocation(latitude, longitude, p.Locations);

        return new PharmacyDto(
            p.ProviderId,
            p.Name,
            null,
            null,
            locResult.Latitude,
            locResult.Longitude,
            openStatus.IsOpenNow,
            openStatus.HoursStatus,
            openStatus.TodayHours,
            locResult.Distance?.DistanceMiles,
            locResult.Distance?.DistanceKm,
            locResult.Distance?.EstimatedDriveMinutes,
            locResult.Distance?.EstimatedWalkMinutes,
            new List<OperatingHoursDto>()
        );
    }

    public async Task<List<PharmacyMedicineListingDto>> SearchByMedicineAsync(PharmacyByMedicineRequest request)
    {
        var listings = await _db.Listings
            .AsNoTracking()
            .Where(l => l.MedicineId == request.MedicineId)
            .Include(l => l.Medicine)
            .Include(l => l.Provider).ThenInclude(p => p.Locations)
            .Include(l => l.StockHistories)
            .ToListAsync();

        var utcNow = DateTime.UtcNow;

        var items = listings
            .Select(l =>
            {
                var openStatus = PharmacyEvaluator.EvaluateOpenStatus(l.Provider, utcNow, request.UtcOffsetMinutes);
                var freshness = PharmacyEvaluator.EvaluateFreshness(l.StockHistories, utcNow);
                var locResult = PharmacyEvaluator.CalculateClosestProviderLocation(
                    request.Latitude,
                    request.Longitude,
                    l.Provider.Locations
                );

                return new PharmacyMedicineListingDto(
                    l.ListingId,
                    l.MedicineId,
                    l.Medicine.Name ?? string.Empty,
                    l.Price,
                    l.StockQuantity,
                    (l.IsAvailable ?? true) && l.StockQuantity > 0,
                    l.ProviderId,
                    l.Provider.Name,
                    null,
                    null,
                    locResult.Latitude,
                    locResult.Longitude,
                    openStatus.IsOpenNow,
                    openStatus.HoursStatus,
                    openStatus.TodayHours,
                    locResult.Distance?.DistanceMiles,
                    locResult.Distance?.DistanceKm,
                    locResult.Distance?.EstimatedDriveMinutes,
                    locResult.Distance?.EstimatedWalkMinutes,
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
