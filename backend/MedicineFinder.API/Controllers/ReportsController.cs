using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicineFinder.Core.DTOs.Report;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IUserReportService _reports;

    public ReportsController(IUserReportService reports) => _reports = reports;

    private int GetPatientId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Return standardized issue report categories for the reporting dropdown.</summary>
    [HttpGet("categories")]
    public IActionResult GetCategories() => Ok(ReportIssueCategories.All);

    /// <summary>Submit feedback or pharmacy accountability report (e.g., Item out of stock, Pharmacy was closed).</summary>
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CreateUserReportRequest request)
    {
        try
        {
            var created = await _reports.CreateUserReportAsync(GetPatientId(), request);
            return CreatedAtAction(nameof(GetMine), null, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>List reports submitted by the authenticated patient.</summary>
    [HttpGet("mine")]
    [Authorize]
    public async Task<ActionResult<List<UserReportDto>>> GetMine()
    {
        return Ok(await _reports.GetReportsByPatientAsync(GetPatientId()));
    }
}
