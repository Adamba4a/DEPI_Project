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

        if (!(listing.IsAvailable ?? true) || listing.StockQuantity <= 0)
            throw new InvalidOperationException("This medicine listing is currently out of stock.");

        listing.StockQuantity -= 1;
        if (listing.StockQuantity == 0)
        {
            listing.IsAvailable = false;
        }

        var now = DateTime.UtcNow;

        var reservation = new Reservation
        {
            PatientId = patientId,
            ListingId = request.ListingId,
            Status = "Confirmed",
            ReservedAt = now
        };

        _db.Reservations.Add(reservation);
        _db.StockHistories.Add(new StockHistory
        {
            ListingId = listing.ListingId,
            Quantity = listing.StockQuantity,
            ChangeType = "Reservation",
            RecordedAt = now
        });

        await _db.SaveChangesAsync();

        return new ReservationDto(
            reservation.ReservationId,
            listing.ListingId,
            listing.MedicineId,
            listing.ProviderId,
            listing.Medicine.Name ?? string.Empty,
            listing.Provider.Name,
            null,
            listing.Price,
            reservation.Status,
            reservation.ReservedAt ?? now
        );
    }

    public async Task<List<ReservationDto>> GetByPatientAsync(int patientId)
    {
        return await _db.Reservations
            .AsNoTracking()
            .Where(r => r.PatientId == patientId)
            .Include(r => r.Listing).ThenInclude(l => l.Medicine)
            .Include(r => r.Listing).ThenInclude(l => l.Provider)
            .OrderByDescending(r => r.ReservedAt)
            .Select(r => new ReservationDto(
                r.ReservationId,
                r.ListingId,
                r.Listing.MedicineId,
                r.Listing.ProviderId,
                r.Listing.Medicine.Name ?? string.Empty,
                r.Listing.Provider.Name,
                null,
                r.Listing.Price,
                r.Status == "Pending" && r.Listing.StockQuantity > 0 ? "Confirmed" : r.Status,
                r.ReservedAt ?? DateTime.UtcNow
            ))
            .ToListAsync();
    }

    public async Task<bool> CancelAsync(int patientId, int reservationId)
    {
        var reservation = await _db.Reservations
            .Include(r => r.Listing)
            .FirstOrDefaultAsync(r => r.ReservationId == reservationId && r.PatientId == patientId);

        if (reservation is null || reservation.Status == "Cancelled")
            return false;

        reservation.Status = "Cancelled";
        reservation.Listing.StockQuantity += 1;
        reservation.Listing.IsAvailable = true;

        _db.StockHistories.Add(new StockHistory
        {
            ListingId = reservation.ListingId,
            Quantity = reservation.Listing.StockQuantity,
            ChangeType = "Cancellation",
            RecordedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return true;
    }
}
