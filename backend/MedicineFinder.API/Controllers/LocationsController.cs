using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.DTOs.Location;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LocationsController : ControllerBase
{
    private readonly ILocationService _locations;

    public LocationsController(ILocationService locations) => _locations = locations;

    private int GetPatientId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task<ActionResult<UserLocationDto>> Save([FromBody] CreateLocationRequest request)
    {
        var saved = await _locations.SaveLocationAsync(GetPatientId(), request);
        return CreatedAtAction(nameof(GetMine), null, saved);
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<UserLocationDto>>> GetMine()
    {
        return Ok(await _locations.GetByPatientAsync(GetPatientId()));
    }
}
