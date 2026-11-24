using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.DTOs.Medicine;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MedicinesController : ControllerBase
{
    private readonly IMedicineService _medicines;

    public MedicinesController(IMedicineService medicines) => _medicines = medicines;

    /// <summary>Search medicines by name, brand, ingredient, or filters.</summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] MedicineSearchRequest request)
    {
        var (items, total) = await _medicines.SearchAsync(request);
        return Ok(new { items, total, request.Page, request.PageSize });
    }

    /// <summary>Get full medicine details including alternatives & listings.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _medicines.GetByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Get alternative medicines for a given medicine.</summary>
    [HttpGet("{id:int}/alternatives")]
    public async Task<IActionResult> GetAlternatives(int id)
    {
        var result = await _medicines.GetAlternativesAsync(id);
        return Ok(result);
    }
}
