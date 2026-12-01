using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Medicine;
using MedicineFinder.Core.Interfaces;
using MedicineFinder.Core.Models;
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
            .Include(m => m.Listings)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var q = request.Query.Trim().ToLower();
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
                m.MedicineId,
                m.Name,
                m.BrandName,
                m.DosageStrength,
                m.Route,
                m.DosageForm,
                m.Ingredient != null ? m.Ingredient.Name : null,
                m.Listings
                    .Where(l => l.IsAvailable && l.StockQuantity > 0)
                    .Select(l => (decimal?)l.Price)
                    .Min(),
                m.Listings.Count(l => l.IsAvailable && l.StockQuantity > 0)
            ))
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<List<MedicineSuggestionDto>> SuggestAsync(string query, int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(query))
            return new List<MedicineSuggestionDto>();

        var trimmed = query.Trim();
        if (trimmed.Length < 3)
            return new List<MedicineSuggestionDto>();

        var q = trimmed.ToLower();
        var clampedLimit = Math.Clamp(limit, 1, 25);

        var matches = await _db.Medicines
            .AsNoTracking()
            .Include(m => m.Ingredient)
            .Include(m => m.Listings)
            .Where(m =>
                m.Name.ToLower().Contains(q) ||
                (m.BrandName != null && m.BrandName.ToLower().Contains(q)) ||
                (m.Ingredient != null && m.Ingredient.Name.ToLower().Contains(q))
            )
            .OrderBy(m => m.Name)
            .Take(clampedLimit)
            .ToListAsync();

        return matches.Select(m =>
        {
            var matchType = m.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
                ? "Name"
                : m.BrandName != null && m.BrandName.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
                    ? "Brand"
                    : "Ingredient";

            var availableListings = m.Listings
                .Where(l => l.IsAvailable && l.StockQuantity > 0)
                .ToList();

            return new MedicineSuggestionDto(
                m.MedicineId,
                m.Name,
                m.BrandName,
                m.Ingredient?.Name,
                m.DosageStrength,
                m.DosageForm,
                availableListings.Count > 0 ? availableListings.Min(l => l.Price) : null,
                availableListings.Count,
                matchType
            );
        }).ToList();
    }

    public async Task<MedicineDetailDto?> GetByIdAsync(
        int medicineId,
        decimal? latitude = null,
        decimal? longitude = null,
        int? utcOffsetMinutes = null,
        bool hideClosed = false,
        string sortBy = "distance",
        decimal? radiusMiles = null)
    {
        var m = await _db.Medicines
            .AsNoTracking()
            .Include(x => x.Ingredient)
            .Include(x => x.Listings).ThenInclude(l => l.Provider).ThenInclude(p => p.OperatingHours)
            .Include(x => x.Listings).ThenInclude(l => l.StockHistories)
            .FirstOrDefaultAsync(x => x.MedicineId == medicineId);

        if (m is null) return null;

        var utcNow = DateTime.UtcNow;

        var listingDtos = m.Listings
            .Select(l =>
            {
                var openStatus = PharmacyEvaluator.EvaluateOpenStatus(l.Provider, utcNow, utcOffsetMinutes);
                var freshness = PharmacyEvaluator.EvaluateFreshness(l.StockHistories, utcNow);
                var distance = PharmacyEvaluator.CalculateDistance(
                    latitude,
                    longitude,
                    l.Provider.Latitude,
                    l.Provider.Longitude
                );

                return new ListingDto(
                    l.ListingId,
                    l.Price,
                    l.StockQuantity,
                    new ProviderSummaryDto(
                        l.Provider.ProviderId,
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
                        distance?.EstimatedWalkMinutes
                    ),
                    l.IsAvailable && l.StockQuantity > 0,
                    freshness.LastObservedAt,
                    freshness.IsStale,
                    freshness.FreshnessStatus
                );
            })
            .Where(l => !hideClosed || l.Provider.IsOpenNow);

        var sortedListings = string.Equals(sortBy, "price", StringComparison.OrdinalIgnoreCase)
            ? listingDtos
                .OrderBy(l => l.Price)
                .ThenBy(l => l.Provider.DistanceMiles ?? decimal.MaxValue)
                .ToList()
            : listingDtos
                .OrderBy(l => l.Provider.DistanceMiles ?? decimal.MaxValue)
                .ThenBy(l => l.Price)
                .ToList();

        var alternatives = await GetAlternativesForSourceAsync(m, latitude, longitude, radiusMiles);

        return new MedicineDetailDto(
            m.MedicineId,
            m.Name,
            m.BrandName,
            m.DosageStrength,
            m.Route,
            m.DosageForm,
            m.Ingredient?.Name,
            alternatives,
            sortedListings
        );
    }

    public async Task<List<AlternativeDto>> GetAlternativesAsync(
        int medicineId,
        decimal? latitude = null,
        decimal? longitude = null,
        decimal? radiusMiles = null)
    {
        var source = await _db.Medicines
            .AsNoTracking()
            .Include(m => m.Ingredient)
            .FirstOrDefaultAsync(m => m.MedicineId == medicineId);

        if (source is null)
            return new List<AlternativeDto>();

        return await GetAlternativesForSourceAsync(source, latitude, longitude, radiusMiles);
    }

    /// <summary>
    /// User Story 6 Substitution Engine:
    /// 1. Matches exact Active Ingredient + Dosage Strength + Route + Dosage Form.
    /// 2. Only displays alternatives actively verified as In Stock (IsAvailable &amp;&amp; StockQuantity > 0)
    ///    within the user's search radius when coordinates/radius are supplied.
    /// </summary>
    private async Task<List<AlternativeDto>> GetAlternativesForSourceAsync(
        Medicine source,
        decimal? latitude,
        decimal? longitude,
        decimal? radiusMiles)
    {
        if (!source.IngredientId.HasValue)
            return new List<AlternativeDto>();

        var candidates = await _db.Medicines
            .AsNoTracking()
            .Include(m => m.Ingredient)
            .Include(m => m.Listings).ThenInclude(l => l.Provider)
            .Where(m => m.MedicineId != source.MedicineId && m.IngredientId == source.IngredientId)
            .ToListAsync();

        var hasOrigin = latitude.HasValue && longitude.HasValue;
        var results = new List<AlternativeDto>();

        foreach (var candidate in candidates)
        {
            if (!NormalizedEquals(candidate.DosageStrength, source.DosageStrength))
                continue;
            if (!NormalizedEquals(candidate.Route, source.Route))
                continue;
            if (!NormalizedEquals(candidate.DosageForm, source.DosageForm))
                continue;

            var inStockListings = candidate.Listings
                .Where(l => l.IsAvailable && l.StockQuantity > 0)
                .Select(l => new
                {
                    Listing = l,
                    Distance = PharmacyEvaluator.CalculateDistance(
                        latitude,
                        longitude,
                        l.Provider.Latitude,
                        l.Provider.Longitude
                    )
                })
                .Where(x =>
                {
                    if (!hasOrigin || !radiusMiles.HasValue)
                        return true;
                    return x.Distance is not null && x.Distance.DistanceMiles <= radiusMiles.Value;
                })
                .OrderBy(x => x.Distance?.DistanceMiles ?? decimal.MaxValue)
                .ThenBy(x => x.Listing.Price)
                .ToList();

            // User Story 6: only display if actively verified as In Stock (within radius if provided)
            if (inStockListings.Count == 0)
                continue;

            var closest = inStockListings[0];
            var lowestPrice = inStockListings.Min(x => x.Listing.Price);

            results.Add(new AlternativeDto(
                candidate.MedicineId,
                candidate.Name,
                candidate.BrandName,
                candidate.DosageStrength,
                candidate.Route,
                candidate.DosageForm,
                candidate.Ingredient?.Name,
                lowestPrice,
                inStockListings.Count,
                closest.Distance?.DistanceMiles,
                closest.Listing.Provider.Name,
                closest.Listing.ListingId
            ));
        }

        return results
            .OrderBy(a => a.ClosestDistanceMiles ?? decimal.MaxValue)
            .ThenBy(a => a.LowestPrice ?? decimal.MaxValue)
            .ToList();
    }

    private static bool NormalizedEquals(string? left, string? right)
    {
        var a = (left ?? string.Empty).Trim();
        var b = (right ?? string.Empty).Trim();
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
