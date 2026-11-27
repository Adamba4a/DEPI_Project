using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Reservation;
using MedicineFinder.Core.Interfaces;
using MedicineFinder.Core.Models;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.Infrastructure.Services;

public class ReservationService : IReservationService
{
    private readonly AppDbContext _db;

    public ReservationService(AppDbContext db) => _db = db;

    public async Task<ReservationDto> CreateAsync(int patientId, CreateReservationRequest request)
    {
        var listing = await _db.Listings
            .Include(l => l.Medicine)
            .Include(l => l.Provider)
            .FirstOrDefaultAsync(l => l.ListingId == request.ListingId)
            ?? throw new KeyNotFoundException("Listing not found.");

        var reservation = new Reservation
        {
            PatientId = patientId,
            ListingId = request.ListingId,
            Status = "Pending",
            ReservedAt = DateTime.UtcNow
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        return new ReservationDto(
            reservation.ReservationId,
            listing.ListingId,
            listing.Medicine.Name,
            listing.Provider.Name,
            reservation.Status,
            reservation.ReservedAt
        );
    }

    public async Task<List<ReservationDto>> GetByPatientAsync(int patientId)
    {
        return await _db.Reservations
            .Where(r => r.PatientId == patientId)
            .Include(r => r.Listing).ThenInclude(l => l.Medicine)
            .Include(r => r.Listing).ThenInclude(l => l.Provider)
            .OrderByDescending(r => r.ReservedAt)
            .Select(r => new ReservationDto(
                r.ReservationId,
                r.ListingId,
                r.Listing.Medicine.Name,
                r.Listing.Provider.Name,
                r.Status,
                r.ReservedAt
            ))
            .ToListAsync();
    }

    public async Task<bool> CancelAsync(int patientId, int reservationId)
    {
        var reservation = await _db.Reservations
            .FirstOrDefaultAsync(r => r.ReservationId == reservationId && r.PatientId == patientId);

        if (reservation is null) return false;

        _db.Reservations.Remove(reservation);
        await _db.SaveChangesAsync();
        return true;
    }
}
