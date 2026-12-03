using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Report;
using MedicineFinder.Core.Interfaces;
using MedicineFinder.Core.Models;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.Infrastructure.Services;

public class WaitlistService : IWaitlistService
{
    private readonly AppDbContext _db;

    public WaitlistService(AppDbContext db) => _db = db;

    public async Task<WaitlistDto> AddToWaitlistAsync(int patientId, CreateWaitlistRequest request)
    {
        var medicine = await _db.Medicines
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.MedicineId == request.MedicineId)
            ?? throw new KeyNotFoundException("Medicine not found.");

        var medicineName = medicine.Name ?? string.Empty;

        UserLocation location;
        if (request.LocationId.HasValue)
        {
            location = await _db.UserLocations
                .FirstOrDefaultAsync(l => l.LocationId == request.LocationId.Value && l.PatientId == patientId)
                ?? throw new KeyNotFoundException("User location not found.");
        }
        else if (request.Latitude.HasValue && request.Longitude.HasValue)
        {
            location = new UserLocation
            {
                PatientId = patientId,
                Latitude = request.Latitude.Value,
                Longitude = request.Longitude.Value,
                RecordedAt = DateTime.UtcNow
            };
            _db.UserLocations.Add(location);
            await _db.SaveChangesAsync();
        }
        else
        {
            location = await _db.UserLocations
                .Where(l => l.PatientId == patientId)
                .OrderByDescending(l => l.RecordedAt)
                .FirstOrDefaultAsync()
                ?? throw new ArgumentException("Please provide your location (latitude/longitude or locationId).");
        }

        var existing = await _db.Waitlists
            .FirstOrDefaultAsync(w => w.PatientId == patientId && w.MedicineId == request.MedicineId);

        if (existing is not null)
        {
            existing.LocationId = location.LocationId;
            existing.MaxRadiusMiles = request.MaxRadiusMiles ?? existing.MaxRadiusMiles ?? 5m;
            await _db.SaveChangesAsync();

            var existingMatches = await FindMatchesForEntryAsync(existing, medicineName, location);
            return new WaitlistDto(
                existing.WaitlistId,
                existing.MedicineId,
                medicineName,
                existing.LocationId,
                location.Latitude,
                location.Longitude,
                existing.MaxRadiusMiles,
                existing.CreatedAt ?? DateTime.UtcNow,
                existingMatches
            );
        }

        var waitlist = new Waitlist
        {
            PatientId = patientId,
            MedicineId = request.MedicineId,
            LocationId = location.LocationId,
            MaxRadiusMiles = request.MaxRadiusMiles ?? 5m,
            CreatedAt = DateTime.UtcNow
        };

        _db.Waitlists.Add(waitlist);
        await _db.SaveChangesAsync();

        var matches = await FindMatchesForEntryAsync(waitlist, medicineName, location);
        return new WaitlistDto(
            waitlist.WaitlistId,
            waitlist.MedicineId,
            medicineName,
            waitlist.LocationId,
            location.Latitude,
            location.Longitude,
            waitlist.MaxRadiusMiles,
            waitlist.CreatedAt ?? DateTime.UtcNow,
            matches
        );
    }

    public async Task<List<WaitlistDto>> GetWaitlistByPatientAsync(int patientId)
    {
        var entries = await _db.Waitlists
            .AsNoTracking()
            .Where(w => w.PatientId == patientId)
            .Include(w => w.Medicine)
            .Include(w => w.Location)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();

        var result = new List<WaitlistDto>(entries.Count);
        foreach (var entry in entries)
        {
            var medName = entry.Medicine.Name ?? string.Empty;
            var matches = await FindMatchesForEntryAsync(entry, medName, entry.Location);
            result.Add(new WaitlistDto(
                entry.WaitlistId,
                entry.MedicineId,
                medName,
                entry.LocationId,
                entry.Location.Latitude,
                entry.Location.Longitude,
                entry.MaxRadiusMiles,
                entry.CreatedAt ?? DateTime.UtcNow,
                matches
            ));
        }

        return result;
    }

    public async Task<bool> RemoveFromWaitlistAsync(int patientId, int waitlistId)
    {
        var entry = await _db.Waitlists
            .FirstOrDefaultAsync(w => w.WaitlistId == waitlistId && w.PatientId == patientId);

        if (entry is null) return false;

        _db.Waitlists.Remove(entry);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<WaitlistNotificationDto>> CheckNotificationsForPatientAsync(int patientId)
    {
        var entries = await _db.Waitlists
            .AsNoTracking()
            .Where(w => w.PatientId == patientId)
            .Include(w => w.Medicine)
            .Include(w => w.Location)
            .ToListAsync();

        var notifications = new List<WaitlistNotificationDto>();
        foreach (var entry in entries)
        {
            var medName = entry.Medicine.Name ?? string.Empty;
            var matches = await FindMatchesForEntryAsync(entry, medName, entry.Location);
            foreach (var match in matches)
            {
                notifications.Add(new WaitlistNotificationDto(
                    NotificationId: $"wl-{entry.WaitlistId}-lst-{match.ListingId}",
                    WaitlistId: entry.WaitlistId,
                    MedicineId: entry.MedicineId,
                    MedicineName: medName,
                    ListingId: match.ListingId,
                    ProviderId: match.ProviderId,
                    PharmacyName: match.PharmacyName,
                    Price: match.Price,
                    DistanceMiles: match.DistanceMiles ?? 0m,
                    Message: $"{medName} is now in stock at {match.PharmacyName} ({match.DistanceMiles} mi away) for EGP {match.Price:F2}.",
                    ReservationDeepLink: match.ReservationDeepLink,
                    TriggeredAt: DateTime.UtcNow
                ));
            }
        }

        return notifications
            .OrderBy(n => n.DistanceMiles)
            .ToList();
    }

    public async Task<int> ScanAllWaitlistsAndNotifyAsync()
    {
        var entries = await _db.Waitlists
            .AsNoTracking()
            .Include(w => w.Medicine)
            .Include(w => w.Location)
            .ToListAsync();

        int totalMatches = 0;
        foreach (var entry in entries)
        {
            var matches = await FindMatchesForEntryAsync(entry, entry.Medicine.Name ?? string.Empty, entry.Location);
            totalMatches += matches.Count;
        }
        return totalMatches;
    }

    private async Task<List<WaitlistMatchDto>> FindMatchesForEntryAsync(
        Waitlist entry,
        string medicineName,
        UserLocation location)
    {
        var listings = await _db.Listings
            .AsNoTracking()
            .Where(l => l.MedicineId == entry.MedicineId && (l.IsAvailable ?? true) && l.StockQuantity > 0)
            .Include(l => l.Provider).ThenInclude(p => p.Locations)
            .ToListAsync();

        var utcNow = DateTime.UtcNow;

        return listings
            .Select(l =>
            {
                var locResult = PharmacyEvaluator.CalculateClosestProviderLocation(
                    location.Latitude,
                    location.Longitude,
                    l.Provider.Locations
                );
                var openStatus = PharmacyEvaluator.EvaluateOpenStatus(l.Provider, utcNow, null);
                return new
                {
                    Listing = l,
                    DistanceMiles = locResult.Distance?.DistanceMiles,
                    openStatus.IsOpenNow
                };
            })
            .Where(x => !entry.MaxRadiusMiles.HasValue ||
                        (x.DistanceMiles.HasValue && x.DistanceMiles.Value <= entry.MaxRadiusMiles.Value))
            .OrderBy(x => x.DistanceMiles ?? decimal.MaxValue)
            .ThenBy(x => x.Listing.Price)
            .Select(x => new WaitlistMatchDto(
                x.Listing.ListingId,
                entry.MedicineId,
                medicineName,
                x.Listing.ProviderId,
                x.Listing.Provider.Name,
                null,
                x.Listing.Price,
                x.DistanceMiles,
                x.IsOpenNow,
                $"/reservations?listingId={x.Listing.ListingId}"
            ))
            .ToList();
    }
}
