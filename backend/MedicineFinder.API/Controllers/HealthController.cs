using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicineFinder.Infrastructure.Data;

namespace MedicineFinder.API.Controllers;

/// <summary>Health and database connectivity diagnostics.</summary>
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _db;

    public HealthController(AppDbContext db) => _db = db;

    [HttpGet]
    public IActionResult Get() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });

    /// <summary>Verify database connectivity and table access.</summary>
    [HttpGet("db")]
    public async Task<IActionResult> CheckDb(CancellationToken cancellationToken)
    {
        try
        {
            var canConnect = await _db.Database.CanConnectAsync(cancellationToken);
            if (!canConnect)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    status = "unreachable",
                    error = "Database connection returned false."
                });
            }

            var medicineCount = await _db.Medicines.CountAsync(cancellationToken);
            var providerCount = await _db.Providers.CountAsync(cancellationToken);

            return Ok(new
            {
                status = "connected",
                medicineCount,
                providerCount,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                status = "error",
                error = ex.InnerException?.Message ?? ex.Message
            });
        }
    }
}
