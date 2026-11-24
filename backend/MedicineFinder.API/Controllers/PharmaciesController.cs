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

    /// <summary>Search pharmacies by name, city, or proximity.</summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] PharmacySearchRequest request)
    {
        var (items, total) = await _pharmacies.SearchAsync(request);
        return Ok(new { items, total, request.Page, request.PageSize });
    }

    /// <summary>Get pharmacy details including operating hours.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _pharmacies.GetByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }
}
