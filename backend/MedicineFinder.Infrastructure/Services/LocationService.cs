using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Location;
using MedicineFinder.Core.Interfaces;
using MedicineFinder.Core.Models;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.Infrastructure.Services;

public class LocationService : ILocationService
{
    private readonly AppDbContext _db;

    public LocationService(AppDbContext db) => _db = db;

    public async Task<UserLocationDto> SaveLocationAsync(int patientId, CreateLocationRequest request)
    {
        var now = DateTime.UtcNow;

        // Avoid flooding USER_LOCATION if the user hasn't moved significantly
        var latest = await _db.UserLocations
            .Where(l => l.PatientId == patientId)
            .OrderByDescending(l => l.RecordedAt)
            .FirstOrDefaultAsync();

        if (latest is not null &&
            Math.Abs(latest.Latitude - request.Latitude) < 0.0001m &&
            Math.Abs(latest.Longitude - request.Longitude) < 0.0001m)
        {
            latest.RecordedAt = now;
            await _db.SaveChangesAsync();
            return new UserLocationDto(latest.LocationId, latest.Latitude, latest.Longitude, latest.RecordedAt ?? now);
        }

        var location = new UserLocation
        {
            PatientId = patientId,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            RecordedAt = now
        };

        _db.UserLocations.Add(location);
        await _db.SaveChangesAsync();

        return new UserLocationDto(location.LocationId, location.Latitude, location.Longitude, location.RecordedAt ?? now);
    }

    public async Task<List<UserLocationDto>> GetByPatientAsync(int patientId)
    {
        return await _db.UserLocations
            .AsNoTracking()
            .Where(l => l.PatientId == patientId)
            .OrderByDescending(l => l.RecordedAt)
            .Take(20)
            .Select(l => new UserLocationDto(l.LocationId, l.Latitude, l.Longitude, l.RecordedAt ?? DateTime.UtcNow))
            .ToListAsync();
    }
}
