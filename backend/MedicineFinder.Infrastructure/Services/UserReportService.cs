using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Report;
using MedicineFinder.Core.Interfaces;
using MedicineFinder.Core.Models;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.Infrastructure.Services;

public class UserReportService : IUserReportService
{
    private readonly AppDbContext _db;

    public UserReportService(AppDbContext db) => _db = db;

    public async Task<UserReportDto> CreateUserReportAsync(int patientId, CreateUserReportRequest request)
    {
        var canonicalCategory = ReportIssueCategories.All.FirstOrDefault(c =>
            string.Equals(c, request.IssueType.Trim(), StringComparison.OrdinalIgnoreCase)
        ) ?? throw new ArgumentException(
            $"Invalid issue category. Allowed categories: {string.Join(", ", ReportIssueCategories.All)}"
        );

        var listing = await _db.Listings
            .AsNoTracking()
            .Include(l => l.Medicine)
            .Include(l => l.Provider)
            .FirstOrDefaultAsync(l => l.ListingId == request.ListingId)
            ?? throw new KeyNotFoundException("Listing not found.");

        if (request.ReservationId.HasValue)
        {
            var reservationExists = await _db.Reservations
                .AsNoTracking()
                .AnyAsync(r => r.ReservationId == request.ReservationId.Value && r.PatientId == patientId);

            if (!reservationExists)
                throw new KeyNotFoundException("Referenced reservation was not found for your account.");
        }

        var now = DateTime.UtcNow;
        var report = new UserReport
        {
            PatientId = patientId,
            ReservationId = request.ReservationId,
            ListingId = request.ListingId,
            IssueType = canonicalCategory,
            PhotoUrl = string.IsNullOrWhiteSpace(request.PhotoUrl) ? null : request.PhotoUrl.Trim(),
            ReportedAt = now
        };

        _db.UserReports.Add(report);
        await _db.SaveChangesAsync();

        return new UserReportDto(
            report.ReportId,
            report.PatientId,
            report.ReservationId,
            report.ListingId,
            listing.Medicine.Name ?? string.Empty,
            listing.Provider.Name,
            report.IssueType,
            report.PhotoUrl,
            report.ReportedAt ?? now
        );
    }

    public async Task<List<UserReportDto>> GetReportsByPatientAsync(int patientId)
    {
        return await _db.UserReports
            .AsNoTracking()
            .Where(r => r.PatientId == patientId)
            .Include(r => r.Listing).ThenInclude(l => l.Medicine)
            .Include(r => r.Listing).ThenInclude(l => l.Provider)
            .OrderByDescending(r => r.ReportedAt)
            .Select(r => new UserReportDto(
                r.ReportId,
                r.PatientId,
                r.ReservationId,
                r.ListingId,
                r.Listing.Medicine.Name ?? string.Empty,
                r.Listing.Provider.Name,
                r.IssueType,
                r.PhotoUrl,
                r.ReportedAt ?? DateTime.UtcNow
            ))
            .ToListAsync();
    }
}
