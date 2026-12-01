using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.DTOs.Pharmacy;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PharmaciesController : ControllerBase
{
    private readonly IPharmacyService _pharmacies;

    public PharmaciesController(IPharmacyService pharmacies) => _pharmacies = pharmacies;

    /// <summary>Search pharmacies by name, city, proximity, and local open status.</summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] PharmacySearchRequest request)
    {
        var (items, total) = await _pharmacies.SearchAsync(request);
        return Ok(new { items, total, request.Page, request.PageSize });
    }

    /// <summary>Find pharmacies carrying a specific medicine, sorted closest-to-furthest with Open Now / Closed status.</summary>
    [HttpGet("by-medicine")]
    public async Task<ActionResult<List<PharmacyMedicineListingDto>>> SearchByMedicine(
        [FromQuery] PharmacyByMedicineRequest request)
    {
        var items = await _pharmacies.SearchByMedicineAsync(request);
        return Ok(items);
    }

    /// <summary>Get pharmacy details including operating hours and current Open Now status.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        [FromQuery] decimal? latitude = null,
        [FromQuery] decimal? longitude = null,
        [FromQuery] int? utcOffsetMinutes = null)
    {
        var result = await _pharmacies.GetByIdAsync(id, latitude, longitude, utcOffsetMinutes);
        return result is null ? NotFound(new { error = "Pharmacy not found." }) : Ok(result);
    }
}
