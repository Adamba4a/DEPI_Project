using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.DTOs.Report;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class WaitlistsController : ControllerBase
{
    private readonly IWaitlistService _waitlists;

    public WaitlistsController(IWaitlistService waitlists) => _waitlists = waitlists;

    private int GetPatientId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Subscribe to out-of-stock waitlist notifications within a travel radius.</summary>
    [HttpPost]
    public async Task<IActionResult> Add([FromBody] CreateWaitlistRequest request)
    {
        try
        {
            var created = await _waitlists.AddToWaitlistAsync(GetPatientId(), request);
            return CreatedAtAction(nameof(GetMine), null, created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Get current patient's active waitlist requests and live matches.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<List<WaitlistDto>>> GetMine()
    {
        return Ok(await _waitlists.GetWaitlistByPatientAsync(GetPatientId()));
    }

    /// <summary>Check active waitlist notifications with reservation deep-links.</summary>
    [HttpGet("notifications")]
    public async Task<ActionResult<List<WaitlistNotificationDto>>> GetNotifications()
    {
        return Ok(await _waitlists.CheckNotificationsForPatientAsync(GetPatientId()));
    }

    /// <summary>Remove a waitlist subscription.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Remove(int id)
    {
        var removed = await _waitlists.RemoveFromWaitlistAsync(GetPatientId(), id);
        return removed ? NoContent() : NotFound(new { error = "Waitlist entry not found." });
    }
}
