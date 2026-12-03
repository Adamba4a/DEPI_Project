using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.DTOs.Pharmacy;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PharmaciesController : ControllerBase
{
    private readonly IPharmacyService _pharmacies;
    private readonly ILocationService _locations;

    public PharmaciesController(IPharmacyService pharmacies, ILocationService locations)
    {
        _pharmacies = pharmacies;
        _locations = locations;
    }

    private async Task<(decimal? Lat, decimal? Lng)> ResolveUserCoordinatesAsync(decimal? lat, decimal? lng)
    {
        if (lat.HasValue && lng.HasValue)
            return (lat, lng);

        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(idClaim, out var patientId))
        {
            var saved = (await _locations.GetByPatientAsync(patientId)).FirstOrDefault();
            if (saved is not null)
                return (saved.Latitude, saved.Longitude);
        }

        return (lat, lng);
    }

    /// <summary>Search pharmacies sorted closest-to-furthest using user coordinates and provider_location.</summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] PharmacySearchRequest request)
    {
        var (lat, lng) = await ResolveUserCoordinatesAsync(request.Latitude, request.Longitude);
        var resolved = request with { Latitude = lat, Longitude = lng };
        var (items, total) = await _pharmacies.SearchAsync(resolved);
        return Ok(new { items, total, resolved.Page, resolved.PageSize });
    }

    /// <summary>Find pharmacies carrying a specific medicine, sorted closest-to-furthest.</summary>
    [HttpGet("by-medicine")]
    public async Task<ActionResult<List<PharmacyMedicineListingDto>>> SearchByMedicine(
        [FromQuery] PharmacyByMedicineRequest request)
    {
        var (lat, lng) = await ResolveUserCoordinatesAsync(request.Latitude, request.Longitude);
        var resolved = request with { Latitude = lat, Longitude = lng };
        var items = await _pharmacies.SearchByMedicineAsync(resolved);
        return Ok(items);
    }

    /// <summary>Get pharmacy details including coordinates and status.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        [FromQuery] decimal? latitude = null,
        [FromQuery] decimal? longitude = null,
        [FromQuery] int? utcOffsetMinutes = null)
    {
        var (lat, lng) = await ResolveUserCoordinatesAsync(latitude, longitude);
        var result = await _pharmacies.GetByIdAsync(id, lat, lng, utcOffsetMinutes);
        return result is null ? NotFound(new { error = "Pharmacy not found." }) : Ok(result);
    }
}
