using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs.Settings;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/settings")]
[Authorize]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _svc;
    public SettingsController(ISettingsService svc) { _svc = svc; }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _svc.GetAllAsync());
    [HttpGet("{key}")]
    public async Task<IActionResult> GetByKey(string key)
    {
        var r = await _svc.GetByKeyAsync(key);
        return r == null ? NotFound() : Ok(r);
    }
    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> Upsert([FromBody] CreateSettingRequest r) => Ok(await _svc.UpsertAsync(r));
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Delete(Guid id) { await _svc.DeleteAsync(id); return NoContent(); }
}
