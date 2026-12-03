using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using SCMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs.Branches;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/branches")]
[Authorize]
public class BranchesController : ControllerBase
{
    private readonly IBranchService _svc;
    private readonly UserManager<ApplicationUser> _users;
    public BranchesController(IBranchService svc, UserManager<ApplicationUser> users) { _svc = svc; _users = users; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private bool IsPrivileged => CurrentRoles.Contains("SuperAdmin") || CurrentRoles.Contains("BusinessOwner");

    private async Task<List<Guid>?> AllowedIdsAsync()
    {
        if (IsPrivileged) return null;
        return await _svc.GetAllowedBranchIdsAsync(CurrentUserId, CurrentRoles);
    }
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] string? region, [FromQuery] bool? active)
        => Ok(await _svc.GetAllAsync(search, region, active, await AllowedIdsAsync(), await CurrentBusinessIdAsync()));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var allowed = await AllowedIdsAsync();
        if (allowed != null && !allowed.Contains(id)) return Forbid();
        var r = await _svc.GetByIdAsync(id);
        if (r == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && r.BusinessProfileId != bid.Value) return Forbid();
        return Ok(r);
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> Create([FromBody] UpsertBranchRequest r)
    {
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue) r.BusinessProfileId = bid.Value;
        return Ok(await _svc.CreateAsync(r));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpsertBranchRequest r)
    {
        var allowed = await AllowedIdsAsync();
        if (allowed != null && !allowed.Contains(id)) return Forbid();
        try { return Ok(await _svc.UpdateAsync(id, r)); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> SetStatus(Guid id, [FromQuery] bool isActive, [FromQuery] bool force = false)
    {
        try { await _svc.SetStatusAsync(id, isActive, force); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpPatch("{id:guid}/set-main")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> SetMain(Guid id)
    {
        try { await _svc.SetMainAsync(id); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpGet("{id:guid}/employees")]
    public async Task<IActionResult> GetEmployees(Guid id)
    {
        var allowed = await AllowedIdsAsync();
        if (allowed != null && !allowed.Contains(id)) return Forbid();
        return Ok(await _svc.GetEmployeesAsync(id));
    }

    [HttpPost("{id:guid}/employees")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> AssignEmployee(Guid id, [FromBody] AssignBranchEmployeeRequest r)
    {
        var allowed = await AllowedIdsAsync();
        if (allowed != null && !allowed.Contains(id)) return Forbid();
        try { await _svc.AssignEmployeeAsync(id, r.UserId); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpDelete("{id:guid}/employees/{userId:guid}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> RemoveEmployee(Guid id, Guid userId)
    {
        var allowed = await AllowedIdsAsync();
        if (allowed != null && !allowed.Contains(id)) return Forbid();
        await _svc.RemoveEmployeeAsync(id, userId);
        return NoContent();
    }
}
