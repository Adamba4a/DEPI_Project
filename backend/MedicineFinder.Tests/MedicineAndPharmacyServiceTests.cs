using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.DTOs.Medicine;
using MedicineFinder.Core.DTOs.Pharmacy;
using MedicineFinder.Core.Models;
using MedicineFinder.Infrastructure.Data;
using MedicineFinder.Infrastructure.Services;
using Xunit;

namespace MedicineFinder.Tests;

public class MedicineAndPharmacyServiceTests
{
    private static AppDbContext CreateSeededDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);

        var paracetamol = new ActiveIngredient { IngredientId = 1, Name = "Paracetamol" };
        var ibuprofen = new ActiveIngredient { IngredientId = 2, Name = "Ibuprofen" };
        db.ActiveIngredients.AddRange(paracetamol, ibuprofen);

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
        var brufen = new Medicine
        {
            MedicineId = 3,
            Name = "Brufen",
            BrandName = "Advil / Abbott",
            IngredientId = 2,
            DosageStrength = "400 mg",
            Route = "Oral",
            DosageForm = "Tablet"
        };
        db.Medicines.AddRange(panadol, adol, brufen);
        db.Alternatives.Add(new Alternative { AlternativeId = 1, MedicineId = 1, AltMedicineId = 2 });

        // Tahrir Square user origin ~ (30.0444, 31.2357)
        var nilePharmacy = new Provider
        {
            ProviderId = 1,
            Name = "Nile Pharmacy",
            City = "Cairo",
            Address = "15 Tahrir Square",
            Latitude = 30.044400m,
            Longitude = 31.235700m,
            IsClosed = false
        };
        var gardenCityPharmacy = new Provider
        {
            ProviderId = 2,
            Name = "Garden City Pharmacy",
            City = "Cairo",
            Address = "7 Corniche El Nil",
            Latitude = 30.037800m,
            Longitude = 31.229400m,
            IsClosed = false
        };
        var heliopolisPharmacy = new Provider
        {
            ProviderId = 3,
            Name = "Heliopolis Care Pharmacy",
            City = "Cairo",
            Address = "25 Baghdad Street",
            Latitude = 30.087800m,
            Longitude = 31.326200m,
            IsClosed = false
        };
        db.Providers.AddRange(nilePharmacy, gardenCityPharmacy, heliopolisPharmacy);

        for (int day = 1; day <= 7; day++)
        {
            db.OperatingHours.Add(new OperatingHours
            {
                ProviderId = 1,
                DayOfWeek = day,
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(23, 0),
                IsClosed = false
            });
            db.OperatingHours.Add(new OperatingHours
            {
                ProviderId = 2,
                DayOfWeek = day,
                OpenTime = day == 5 ? null : new TimeOnly(9, 0),
                CloseTime = day == 5 ? null : new TimeOnly(23, 0),
                IsClosed = day == 5 // Closed on Friday
            });
            db.OperatingHours.Add(new OperatingHours
            {
                ProviderId = 3,
                DayOfWeek = day,
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(23, 0),
                IsClosed = false
            });
        }

        db.Listings.AddRange(
            new Listing { ListingId = 1, MedicineId = 1, ProviderId = 1, Price = 55m, StockQuantity = 40, IsAvailable = true },
            new Listing { ListingId = 2, MedicineId = 1, ProviderId = 2, Price = 58m, StockQuantity = 12, IsAvailable = true },
            new Listing { ListingId = 3, MedicineId = 1, ProviderId = 3, Price = 49m, StockQuantity = 20, IsAvailable = true },
            new Listing { ListingId = 4, MedicineId = 2, ProviderId = 3, Price = 42m, StockQuantity = 30, IsAvailable = true },
            new Listing { ListingId = 5, MedicineId = 3, ProviderId = 1, Price = 75m, StockQuantity = 18, IsAvailable = true }
        );

        db.SaveChanges();
        return db;
    }

    [Fact]
    public async Task SuggestAsync_RequiresAtLeastThreeCharacters_AndMatchesBrandAndIngredient()
    {
        await using var db = CreateSeededDbContext();
        var service = new MedicineService(db);

        // Fewer than 3 characters => empty list
        var tooShort = await service.SuggestAsync("Pa");
        Assert.Empty(tooShort);

        // Ingredient match ("Paracetamol") returns both Panadol & Adol
        var byIngredient = await service.SuggestAsync("Par");
        Assert.Equal(2, byIngredient.Count);
        Assert.All(byIngredient, item => Assert.Equal("Paracetamol", item.IngredientName));

        // Brand match ("Advil")
        var byBrand = await service.SuggestAsync("Adv");
        Assert.Single(byBrand);
        Assert.Equal("Brufen", byBrand[0].Name);
        Assert.Equal("Brand", byBrand[0].MatchType);
    }

    [Fact]
    public async Task SearchAsync_FindsBothBrandNameAndActiveIngredient()
    {
        await using var db = CreateSeededDbContext();
        var service = new MedicineService(db);

        var (byIngredient, total1) = await service.SearchAsync(new MedicineSearchRequest(Query: "Ibuprofen"));
        Assert.Equal(1, total1);
        Assert.Equal("Brufen", byIngredient[0].Name);

        var (byName, total2) = await service.SearchAsync(new MedicineSearchRequest(Query: "Panadol"));
        Assert.Equal(1, total2);
        Assert.Equal(49m, byName[0].LowestPrice);
        Assert.Equal(3, byName[0].AvailableProviderCount);
    }

    [Fact]
    public void PharmacyEvaluator_EvaluatesOpenNowAndClosedCorrectly()
    {
        var provider = new Provider
        {
            ProviderId = 2,
            Name = "Garden City Pharmacy",
            IsClosed = false,
            OperatingHours = new List<OperatingHours>
            {
                new() { DayOfWeek = 1, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(23, 0), IsClosed = false },
                new() { DayOfWeek = 5, OpenTime = null, CloseTime = null, IsClosed = true }
            }
        };

        // Monday 14:00 => Open Now
        var mondayAfternoon = new DateTime(2026, 11, 30, 14, 0, 0);
        var openRes = PharmacyEvaluator.EvaluateOpenStatusAtLocalTime(provider, mondayAfternoon);
        Assert.True(openRes.IsOpenNow);
        Assert.Equal("Open Now", openRes.HoursStatus);

        // Monday 23:30 => Closed
        var mondayLate = new DateTime(2026, 11, 30, 23, 30, 0);
        var lateRes = PharmacyEvaluator.EvaluateOpenStatusAtLocalTime(provider, mondayLate);
        Assert.False(lateRes.IsOpenNow);
        Assert.Equal("Closed", lateRes.HoursStatus);

        // Friday (day_of_week = 5) => Closed today
        var fridayAfternoon = new DateTime(2026, 12, 4, 14, 0, 0);
        var fridayRes = PharmacyEvaluator.EvaluateOpenStatusAtLocalTime(provider, fridayAfternoon);
        Assert.False(fridayRes.IsOpenNow);
        Assert.Equal("Closed today", fridayRes.TodayHours);
    }

    [Fact]
    public async Task SearchByMedicineAsync_SortsClosestToFurthest_AndSupportsHideClosed()
    {
        await using var db = CreateSeededDbContext();

        // Mark Heliopolis Pharmacy globally closed so HideClosed behavior is deterministic regardless of wall clock time
        var heliopolis = await db.Providers.FindAsync(3);
        heliopolis!.IsClosed = true;
        await db.SaveChangesAsync();

        var service = new PharmacyService(db);

        // User standing at Tahrir Square (30.0444, 31.2357)
        var allResults = await service.SearchByMedicineAsync(new PharmacyByMedicineRequest(
            MedicineId: 1,
            Latitude: 30.044400m,
            Longitude: 31.235700m,
            HideClosed: false,
            SortBy: "distance"
        ));

        Assert.Equal(3, allResults.Count);
        // Nile Pharmacy is at exact origin (0 mi), Garden City (~0.6 mi), Heliopolis (~6.2 mi)
        Assert.Equal("Nile Pharmacy", allResults[0].PharmacyName);
        Assert.Equal("Garden City Pharmacy", allResults[1].PharmacyName);
        Assert.Equal("Heliopolis Care Pharmacy", allResults[2].PharmacyName);
        Assert.False(allResults[2].IsOpenNow);
        Assert.Equal("Closed", allResults[2].HoursStatus);

        // When HideClosed = true, Heliopolis is excluded
        var openOnly = await service.SearchByMedicineAsync(new PharmacyByMedicineRequest(
            MedicineId: 1,
            Latitude: 30.044400m,
            Longitude: 31.235700m,
            HideClosed: true,
            SortBy: "distance"
        ));

        Assert.DoesNotContain(openOnly, x => x.ProviderId == 3);
    }
}
