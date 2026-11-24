using Microsoft.AspNetCore.Mvc;

namespace MedicineFinder.API.Controllers;

/// <summary>Simple health-check endpoint.</summary>
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
}
