using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Users;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize(Roles = "SuperAdmin")]
public class UsersController : ControllerBase
{
    private readonly IUserService _svc;
    public UsersController(IUserService svc) { _svc = svc; }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] PagedQuery q) => Ok(await _svc.GetPagedAsync(q));
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var r = await _svc.GetByIdAsync(id);
        return r == null ? NotFound() : Ok(r);
    }
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest r)
    {
        try { return Ok(await _svc.CreateAsync(r)); }
        catch (InvalidOperationException e) { return BadRequest(new { message = e.Message }); }
    }
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest r)
    {
        try { return Ok(await _svc.UpdateAsync(id, r)); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try { await _svc.DeleteAsync(id); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }
    [HttpPost("{id:guid}/roles")]
    public async Task<IActionResult> AssignRole(Guid id, [FromBody] string role)
    {
        try { await _svc.AssignRoleAsync(id, role); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }
    [HttpPut("{id:guid}/roles")]
    public async Task<IActionResult> SetRoles(Guid id, [FromBody] string role)
    {
        try { await _svc.AssignRoleAsync(id, role); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] bool isActive)
    {
        try { await _svc.SetStatusAsync(id, isActive); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }
}
