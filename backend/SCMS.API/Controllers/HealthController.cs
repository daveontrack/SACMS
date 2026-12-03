using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1")]
public class HealthController : ControllerBase
{
    private readonly IApplicationDbContext _db;
    public HealthController(IApplicationDbContext db) { _db = db; }

    [HttpGet("health")]
    public IActionResult Get() => Ok(new { status = "Healthy", timestamp = DateTime.UtcNow });

    [HttpGet("health/live")]
    public IActionResult Live() => Ok(new { status = "Healthy", timestamp = DateTime.UtcNow });

    [HttpGet("health/ready")]
    public async Task<IActionResult> Ready()
    {
        try
        {
            var canConnect = await _db.Database.CanConnectAsync();
            if (!canConnect) return StatusCode(503, new { status = "Unhealthy", database = "Unavailable", timestamp = DateTime.UtcNow });
            return Ok(new { status = "Healthy", database = "Available", timestamp = DateTime.UtcNow });
        }
        catch
        {
            return StatusCode(503, new { status = "Unhealthy", database = "Unavailable", timestamp = DateTime.UtcNow });
        }
    }
}
