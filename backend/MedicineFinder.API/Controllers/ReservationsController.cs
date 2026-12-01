using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.DTOs.Reservation;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReservationsController : ControllerBase
{
    private readonly IReservationService _reservations;

    public ReservationsController(IReservationService reservations) => _reservations = reservations;

    private int GetPatientId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Reserve an in-stock medicine listing.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReservationRequest request)
    {
        try
        {
            var result = await _reservations.CreateAsync(GetPatientId(), request);
            return CreatedAtAction(nameof(GetMine), null, result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>Get current user's reservation receipts.</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine()
    {
        var result = await _reservations.GetByPatientAsync(GetPatientId());
        return Ok(result);
    }

    /// <summary>Cancel a reservation and restore listing stock.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var success = await _reservations.CancelAsync(GetPatientId(), id);
        return success ? NoContent() : NotFound(new { error = "Active reservation not found." });
    }
}
