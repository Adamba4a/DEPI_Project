using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShortagesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ShortagesController(AppDbContext db) => _db = db;

    /// <summary>List active unresolved medicine shortages.</summary>
    [HttpGet]
    public async Task<IActionResult> GetActive()
    {
        var items = await _db.ShortagePredictions
            .AsNoTracking()
            .Where(s => s.ResolvedAt == null)
            .Include(s => s.Medicine).ThenInclude(m => m.Ingredient)
            .OrderByDescending(s => s.DetectedAt)
            .Select(s => new
            {
                s.ShortageId,
                s.MedicineId,
                MedicineName = s.Medicine.Name,
                s.Medicine.BrandName,
                IngredientName = s.Medicine.Ingredient != null ? s.Medicine.Ingredient.Name : null,
                s.Severity,
                s.DetectedAt
            })
            .ToListAsync();

        return Ok(items);
    }
}
