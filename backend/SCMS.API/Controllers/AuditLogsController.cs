using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/audit-logs")]
[Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant,Manager")]
public class AuditLogsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public AuditLogsController(AppDbContext db, UserManager<ApplicationUser> users) { _db = db; _users = users; }

    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        if (roles.Contains("SuperAdmin")) return null;
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var u = await _users.FindByIdAsync(userId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? action = null, [FromQuery] string? entity = null, [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null)
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.AuditLogs.AsQueryable();
        if (action != null) q = q.Where(a => a.Action == action);
        if (entity != null) q = q.Where(a => a.Entity == entity);
        if (from.HasValue) q = q.Where(a => a.Timestamp >= from.Value);
        if (to.HasValue) q = q.Where(a => a.Timestamp <= to.Value);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(a => a.Timestamp).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return Ok(new { total, items });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var item = await _db.AuditLogs.FindAsync(id);
        if (item == null) return NotFound();
        return Ok(item);
    }
}