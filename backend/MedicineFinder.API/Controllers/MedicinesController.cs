using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.DTOs.Medicine;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MedicinesController : ControllerBase
{
    private readonly IMedicineService _medicines;
    private readonly ILocationService _locations;

    public MedicinesController(IMedicineService medicines, ILocationService locations)
    {
        _medicines = medicines;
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

    /// <summary>Search medicines by name, brand, active ingredient, or filters.</summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] MedicineSearchRequest request)
    {
        var (items, total) = await _medicines.SearchAsync(request);
        return Ok(new { items, total, request.Page, request.PageSize });
    }

    /// <summary>Real-time predictive autocomplete suggestions (activates once query has >= 3 characters).</summary>
    [HttpGet("suggest")]
    public async Task<ActionResult<List<MedicineSuggestionDto>>> Suggest(
        [FromQuery] string q = "",
        [FromQuery] int limit = 10)
    {
        var suggestions = await _medicines.SuggestAsync(q, limit);
        return Ok(suggestions);
    }

    /// <summary>Get full medicine details including verified alternatives and pharmacy listings sorted closest-first.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        [FromQuery] decimal? latitude = null,
        [FromQuery] decimal? longitude = null,
        [FromQuery] int? utcOffsetMinutes = null,
        [FromQuery] bool hideClosed = false,
        [FromQuery] string sortBy = "distance",
        [FromQuery] decimal? radiusMiles = null)
    {
        var (lat, lng) = await ResolveUserCoordinatesAsync(latitude, longitude);
        var result = await _medicines.GetByIdAsync(id, lat, lng, utcOffsetMinutes, hideClosed, sortBy, radiusMiles);
        return result is null ? NotFound(new { error = "Medicine not found." }) : Ok(result);
    }

    /// <summary>Get clinically equivalent in-stock alternative medicines within optional search radius.</summary>
    [HttpGet("{id:int}/alternatives")]
    public async Task<IActionResult> GetAlternatives(
        int id,
        [FromQuery] decimal? latitude = null,
        [FromQuery] decimal? longitude = null,
        [FromQuery] decimal? radiusMiles = null)
    {
        var (lat, lng) = await ResolveUserCoordinatesAsync(latitude, longitude);
        var result = await _medicines.GetAlternativesAsync(id, lat, lng, radiusMiles);
        return Ok(result);
    }
}
