using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Report;
using MedicineFinder.Core.DTOs.Reservation;
using MedicineFinder.Core.Models;
using MedicineFinder.Infrastructure.Data;
using MedicineFinder.Infrastructure.Services;
using Xunit;

namespace MedicineFinder.Tests;

public class UserStories567Tests
{
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static async Task<AppDbContext> SeedClinicalAndPharmacyDataAsync()
    {
        var db = CreateDbContext();

        var paracetamol = new ActiveIngredient { IngredientId = 1, Name = "Paracetamol" };
        db.ActiveIngredients.Add(paracetamol);

        // Source medicine: 500 mg Oral Tablet
        var panadol = new Medicine
        {
            MedicineId = 1,
            Name = "Panadol",
            BrandName = "GSK",
            IngredientId = 1,
            DosageStrength = "500 mg",
            Route = "Oral",
            DosageForm = "Tablet"
        };
        // Valid equivalent: exact same ingredient, 500 mg, Oral, Tablet
        var adol = new Medicine
        {
            MedicineId = 2,
            Name = "Adol",
            BrandName = "Hikma",
            IngredientId = 1,
            DosageStrength = "500 mg",
            Route = "Oral",
            DosageForm = "Tablet"
        };
        // Invalid equivalent: Liquid instead of Tablet
        var panadolSyrup = new Medicine
        {
            MedicineId = 3,
            Name = "Panadol Syrup",
            BrandName = "GSK",
            IngredientId = 1,
            DosageStrength = "500 mg",
            Route = "Oral",
            DosageForm = "Liquid"
        };
        // Invalid equivalent: 1000 mg instead of 500 mg
        var panadolStrong = new Medicine
        {
            MedicineId = 4,
            Name = "Panadol 1000",
            BrandName = "GSK",
            IngredientId = 1,
            DosageStrength = "1000 mg",
            Route = "Oral",
            DosageForm = "Tablet"
        };
        // Valid formula, but ONLY in stock far away (outside 5 mi radius)
        var cetalFar = new Medicine
        {
            MedicineId = 5,
            Name = "Cetal",
            BrandName = "EIPICO",
            IngredientId = 1,
            DosageStrength = "500 mg",
            Route = "Oral",
            DosageForm = "Tablet"
        };

        db.Medicines.AddRange(panadol, adol, panadolSyrup, panadolStrong, cetalFar);

        // Near pharmacy (~0.6 mi from Tahrir 30.0444, 31.2357)
        var nearPharmacy = new Provider
        {
            ProviderId = 1,
            Name = "Nile Pharmacy",
            City = "Cairo",
            Address = "15 Tahrir Square",
            Latitude = 30.044400m,
            Longitude = 31.235700m
        };
        // Far pharmacy (~6.2 mi from Tahrir)
        var farPharmacy = new Provider
        {
            ProviderId = 2,
            Name = "Heliopolis Care Pharmacy",
            City = "Cairo",
            Address = "25 Baghdad St",
            Latitude = 30.087800m,
            Longitude = 31.326200m
        };
        db.Providers.AddRange(nearPharmacy, farPharmacy);

        db.Listings.AddRange(
            // Panadol out of stock nearby, in stock far away
            new Listing { ListingId = 1, MedicineId = 1, ProviderId = 1, Price = 55m, StockQuantity = 0, IsAvailable = false },
            new Listing { ListingId = 2, MedicineId = 1, ProviderId = 2, Price = 54m, StockQuantity = 5, IsAvailable = true },
            // Adol in stock nearby
            new Listing { ListingId = 3, MedicineId = 2, ProviderId = 1, Price = 42m, StockQuantity = 3, IsAvailable = true },
            // Syrup in stock nearby (must be excluded due to dosage form)
            new Listing { ListingId = 4, MedicineId = 3, ProviderId = 1, Price = 60m, StockQuantity = 10, IsAvailable = true },
            // 1000 mg in stock nearby (must be excluded due to dosage strength)
            new Listing { ListingId = 5, MedicineId = 4, ProviderId = 1, Price = 70m, StockQuantity = 10, IsAvailable = true },
            // Cetal only in stock at far pharmacy (outside 5-mile radius)
            new Listing { ListingId = 6, MedicineId = 5, ProviderId = 2, Price = 40m, StockQuantity = 8, IsAvailable = true }
        );

        db.Patients.Add(new Patient
        {
            PatientId = 1,
            Name = "Sara Test",
            Username = "sara@test.com",
            PasswordHash = "hash"
        });

        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task GetAlternativesAsync_EnforcesExactIngredientStrengthRouteForm_AndRadiusStock()
    {
        await using var db = await SeedClinicalAndPharmacyDataAsync();
        var service = new MedicineService(db);

        var alternatives = await service.GetAlternativesAsync(
            medicineId: 1,
            latitude: 30.044400m,
            longitude: 31.235700m,
            radiusMiles: 5m
        );

        Assert.Single(alternatives);
        Assert.Equal("Adol", alternatives[0].Name);
        Assert.Equal(42m, alternatives[0].LowestPrice);
        Assert.Equal("Nile Pharmacy", alternatives[0].ClosestPharmacyName);
        Assert.Equal(3, alternatives[0].ClosestListingId);
    }

    [Fact]
    public async Task WaitlistService_TriggersDeepLinkNotification_WhenRestockedWithinRadius()
    {
        await using var db = await SeedClinicalAndPharmacyDataAsync();
        var waitlistService = new WaitlistService(db);

        // Subscribe to Panadol within 3 miles of Tahrir Square (currently listing 1 is 0 stock, listing 2 is > 5 miles away)
        var entry = await waitlistService.AddToWaitlistAsync(1, new CreateWaitlistRequest(
            MedicineId: 1,
            Latitude: 30.044400m,
            Longitude: 31.235700m,
            MaxRadiusMiles: 3m
        ));

        Assert.Empty(entry.Matches);
        Assert.Empty(await waitlistService.CheckNotificationsForPatientAsync(1));

        // Simulate incoming pharmacy inventory update at Nile Pharmacy (0 mi away)
        var nearListing = await db.Listings.FindAsync(1);
        nearListing!.StockQuantity = 10;
        nearListing.IsAvailable = true;
        await db.SaveChangesAsync();

        var notifications = await waitlistService.CheckNotificationsForPatientAsync(1);
        Assert.Single(notifications);
        Assert.Equal("/reservations?listingId=1", notifications[0].ReservationDeepLink);
        Assert.Equal("Nile Pharmacy", notifications[0].PharmacyName);
    }

    [Fact]
    public async Task ReservationService_DecrementsAndRestoresStock_AndLogsStockHistory()
    {
        await using var db = await SeedClinicalAndPharmacyDataAsync();
        var reservationService = new ReservationService(db);

        // Out-of-stock listing cannot be reserved
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            reservationService.CreateAsync(1, new CreateReservationRequest(1))
        );

        // Reserve listing 3 (Adol, initial stock = 3)
        var created = await reservationService.CreateAsync(1, new CreateReservationRequest(3));
        Assert.Equal("Pending", created.Status);

        var listingAfterReserve = await db.Listings.FindAsync(3);
        Assert.Equal(2, listingAfterReserve!.StockQuantity);
        Assert.True(listingAfterReserve.IsAvailable);

        // Cancel reservation => restores stock to 3 and logs Cancellation
        var cancelled = await reservationService.CancelAsync(1, created.ReservationId);
        Assert.True(cancelled);

        var listingAfterCancel = await db.Listings.FindAsync(3);
        Assert.Equal(3, listingAfterCancel!.StockQuantity);

        var historyTypes = await db.StockHistories.Select(h => h.ChangeType).ToListAsync();
        Assert.Contains("Reservation", historyTypes);
        Assert.Contains("Cancellation", historyTypes);
    }

    [Fact]
    public async Task UserReportService_ValidatesStandardizedCategory_AndLinksOptionalReservationAndPhoto()
    {
        await using var db = await SeedClinicalAndPharmacyDataAsync();
        var reservationService = new ReservationService(db);
        var reportService = new UserReportService(db);

        var reservation = await reservationService.CreateAsync(1, new CreateReservationRequest(3));

        // Rejects non-standard category
        await Assert.ThrowsAsync<ArgumentException>(() =>
            reportService.CreateUserReportAsync(1, new CreateUserReportRequest(
                ReservationId: reservation.ReservationId,
                ListingId: 3,
                IssueType: "Random unsupported category",
                PhotoUrl: null
            ))
        );

        // Accepts standardized category + optional photo URL
        var report = await reportService.CreateUserReportAsync(1, new CreateUserReportRequest(
            ReservationId: reservation.ReservationId,
            ListingId: 3,
            IssueType: "item out of stock",
            PhotoUrl: "/uploads/reports/evidence.jpg"
        ));

        Assert.Equal("Item out of stock", report.IssueType);
        Assert.Equal("/uploads/reports/evidence.jpg", report.PhotoUrl);
        Assert.Equal(reservation.ReservationId, report.ReservationId);
        Assert.Single(await reportService.GetReportsByPatientAsync(1));
    }
}
