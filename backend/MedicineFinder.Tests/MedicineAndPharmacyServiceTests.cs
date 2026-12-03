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

        var nilePharmacy = new Provider { ProviderId = 1, Name = "Nile Pharmacy", IsClosed = false };
        var gardenCityPharmacy = new Provider { ProviderId = 2, Name = "Garden City Pharmacy", IsClosed = false };
        var heliopolisPharmacy = new Provider { ProviderId = 3, Name = "Heliopolis Care Pharmacy", IsClosed = true };
        db.Providers.AddRange(nilePharmacy, gardenCityPharmacy, heliopolisPharmacy);

        db.ProviderLocations.AddRange(
            new ProviderLocation { LocationId = 1, ProviderId = 1, Latitude = 30.044400m, Longitude = 31.235700m }, // ~0 mi from Tahrir
            new ProviderLocation { LocationId = 2, ProviderId = 2, Latitude = 30.037800m, Longitude = 31.229400m }, // ~0.6 mi from Tahrir
            new ProviderLocation { LocationId = 3, ProviderId = 3, Latitude = 30.087800m, Longitude = 31.326200m }  // ~6.2 mi from Tahrir
        );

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

        var tooShort = await service.SuggestAsync("Pa");
        Assert.Empty(tooShort);

        var byIngredient = await service.SuggestAsync("Par");
        Assert.Equal(2, byIngredient.Count);
        Assert.All(byIngredient, item => Assert.Equal("Paracetamol", item.IngredientName));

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
    public void PharmacyEvaluator_EvaluatesIsClosedFlagAndClosestProviderLocation()
    {
        var openProvider = new Provider { ProviderId = 1, Name = "Nile Pharmacy", IsClosed = false };
        var closedProvider = new Provider { ProviderId = 2, Name = "Closed Pharmacy", IsClosed = true };

        Assert.True(PharmacyEvaluator.EvaluateOpenStatus(openProvider).IsOpenNow);
        Assert.Equal("Open Now", PharmacyEvaluator.EvaluateOpenStatus(openProvider).HoursStatus);

        Assert.False(PharmacyEvaluator.EvaluateOpenStatus(closedProvider).IsOpenNow);
        Assert.Equal("Closed", PharmacyEvaluator.EvaluateOpenStatus(closedProvider).HoursStatus);

        // Multi-branch provider_location selects the closest branch to user coordinates
        var branches = new List<ProviderLocation>
        {
            new() { LocationId = 10, ProviderId = 1, Latitude = 30.087800m, Longitude = 31.326200m }, // far (~6.2 mi)
            new() { LocationId = 11, ProviderId = 1, Latitude = 30.044500m, Longitude = 31.235800m }  // close (~0.01 mi)
        };

        var closest = PharmacyEvaluator.CalculateClosestProviderLocation(30.044400m, 31.235700m, branches);
        Assert.Equal(30.044500m, closest.Latitude);
        Assert.NotNull(closest.Distance);
        Assert.True(closest.Distance!.DistanceMiles < 0.1m);
    }

    [Fact]
    public async Task SearchByMedicineAsync_SortsClosestToFurthest_AndSupportsHideClosed()
    {
        await using var db = CreateSeededDbContext();
        var service = new PharmacyService(db);

        var allResults = await service.SearchByMedicineAsync(new PharmacyByMedicineRequest(
            MedicineId: 1,
            Latitude: 30.044400m,
            Longitude: 31.235700m,
            HideClosed: false,
            SortBy: "distance"
        ));

        Assert.Equal(3, allResults.Count);
        Assert.Equal("Nile Pharmacy", allResults[0].PharmacyName);
        Assert.Equal("Garden City Pharmacy", allResults[1].PharmacyName);
        Assert.Equal("Heliopolis Care Pharmacy", allResults[2].PharmacyName);
        Assert.False(allResults[2].IsOpenNow);
        Assert.Equal("Closed", allResults[2].HoursStatus);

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
