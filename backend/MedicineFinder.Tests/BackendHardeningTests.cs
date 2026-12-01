using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using MedicineFinder.API.Middleware;
using MedicineFinder.Core.Models;
using MedicineFinder.Infrastructure.Data;
using MedicineFinder.Infrastructure.Services;
using Xunit;

namespace MedicineFinder.Tests;

public class BackendHardeningTests
{
    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "MedicineFinder.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), $"mf-test-{Guid.NewGuid():N}");
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public async Task ExceptionMiddleware_MapsExceptionsToExpectedStatusCodesAndJson()
    {
        var env = new FakeHostEnvironment { EnvironmentName = Environments.Production };

        var cases = new (Exception Ex, int ExpectedStatus, string ExpectedError)[]
        {
            (new ArgumentException("Bad input"), 400, "Bad input"),
            (new KeyNotFoundException("Not found"), 404, "Not found"),
            (new UnauthorizedAccessException("Nope"), 401, "Invalid credentials provided."),
            (new InvalidOperationException("Conflict state"), 409, "Conflict state"),
            (new Exception("Secret stack info"), 500, "An unexpected server error occurred.")
        };

        foreach (var (ex, expectedStatus, expectedError) in cases)
        {
            var middleware = new ExceptionMiddleware(
                _ => Task.FromException(ex),
                NullLogger<ExceptionMiddleware>.Instance,
                env
            );

            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(context);

            Assert.Equal(expectedStatus, context.Response.StatusCode);
            Assert.StartsWith("application/json", context.Response.ContentType);

            context.Response.Body.Position = 0;
            using var doc = await JsonDocument.ParseAsync(context.Response.Body);
            Assert.Equal(expectedError, doc.RootElement.GetProperty("error").GetString());
        }
    }

    [Fact]
    public void EvaluateFreshness_DetectsVerifiedUnverifiedAndMayBeOutdated()
    {
        var now = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

        var verified = PharmacyEvaluator.EvaluateFreshness(
            new[] { new StockHistory { RecordedAt = now.AddHours(-2) } },
            now
        );
        Assert.False(verified.IsStale);
        Assert.Equal("Verified", verified.FreshnessStatus);

        var unverified = PharmacyEvaluator.EvaluateFreshness(
            new[] { new StockHistory { RecordedAt = now.AddHours(-30) } },
            now
        );
        Assert.True(unverified.IsStale);
        Assert.Equal("Unverified", unverified.FreshnessStatus);

        var outdated = PharmacyEvaluator.EvaluateFreshness(
            new[] { new StockHistory { RecordedAt = now.AddDays(-9) } },
            now
        );
        Assert.True(outdated.IsStale);
        Assert.Equal("May be outdated", outdated.FreshnessStatus);

        var empty = PharmacyEvaluator.EvaluateFreshness(Array.Empty<StockHistory>(), now);
        Assert.True(empty.IsStale);
        Assert.Null(empty.LastObservedAt);
        Assert.Equal("Unverified", empty.FreshnessStatus);
    }

    [Fact]
    public async Task MedicineService_IncludesFreshnessInListingDetails()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);
        db.ActiveIngredients.Add(new ActiveIngredient { IngredientId = 1, Name = "Paracetamol" });
        db.Medicines.Add(new Medicine { MedicineId = 1, Name = "Panadol", IngredientId = 1 });
        db.Providers.Add(new Provider { ProviderId = 1, Name = "Nile Pharmacy" });
        db.Listings.Add(new Listing { ListingId = 1, MedicineId = 1, ProviderId = 1, Price = 50m, StockQuantity = 5, IsAvailable = true });
        db.StockHistories.Add(new StockHistory { StockId = 1, ListingId = 1, Quantity = 5, RecordedAt = DateTime.UtcNow.AddDays(-8) });
        await db.SaveChangesAsync();

        var service = new MedicineService(db);
        var detail = await service.GetByIdAsync(1);

        Assert.NotNull(detail);
        var listing = Assert.Single(detail!.Listings);
        Assert.True(listing.IsStale);
        Assert.Equal("May be outdated", listing.FreshnessStatus);
        Assert.NotNull(listing.LastObservedAt);
    }

    [Fact]
    public async Task LocalFileStorageService_SavesAllowedImages_AndRejectsInvalidExtensions()
    {
        var env = new FakeHostEnvironment();
        try
        {
            var storage = new LocalFileStorageService(env);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                storage.SaveReportPhotoAsync(new MemoryStream(new byte[] { 1, 2, 3 }), "malware.exe")
            );

            var url = await storage.SaveReportPhotoAsync(new MemoryStream(new byte[] { 1, 2, 3 }), "closed.png");
            Assert.StartsWith("/uploads/reports/", url);
            Assert.EndsWith(".png", url);
        }
        finally
        {
            if (Directory.Exists(env.ContentRootPath))
                Directory.Delete(env.ContentRootPath, recursive: true);
        }
    }
}
