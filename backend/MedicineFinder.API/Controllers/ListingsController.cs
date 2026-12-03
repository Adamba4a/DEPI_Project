using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ListingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ListingsController(AppDbContext db) => _db = db;

    /// <summary>Get listing summary (used for reservation deep-links and pharmacy issue reports).</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var listing = await _db.Listings
            .AsNoTracking()
            .Where(l => l.ListingId == id)
            .Include(l => l.Medicine)
            .Include(l => l.Provider)
            .Select(l => new
            {
                l.ListingId,
                l.MedicineId,
                MedicineName = l.Medicine.Name ?? string.Empty,
                l.Medicine.DosageStrength,
                l.ProviderId,
                PharmacyName = l.Provider.Name,
                Address = (string?)null,
                City = (string?)null,
                l.Price,
                l.StockQuantity,
                IsAvailable = (l.IsAvailable ?? true) && l.StockQuantity > 0
            })
            .FirstOrDefaultAsync();

        return listing is null ? NotFound(new { error = "Listing not found." }) : Ok(listing);
    }

    /// <summary>List listings for a specific pharmacy provider (for reporting from a pharmacy profile).</summary>
    [HttpGet("by-provider/{providerId:int}")]
    public async Task<IActionResult> GetByProvider(int providerId)
    {
        var items = await _db.Listings
            .AsNoTracking()
            .Where(l => l.ProviderId == providerId)
            .Include(l => l.Medicine)
            .OrderBy(l => l.Medicine.Name)
            .Select(l => new
            {
                l.ListingId,
                l.MedicineId,
                MedicineName = l.Medicine.Name ?? string.Empty,
                l.Medicine.DosageStrength,
                l.Price,
                l.StockQuantity,
                IsAvailable = (l.IsAvailable ?? true) && l.StockQuantity > 0
            })
            .ToListAsync();

        return Ok(items);
    }
}
