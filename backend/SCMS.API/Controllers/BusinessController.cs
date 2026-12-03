using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SCMS.Application.DTOs.Business;
using SCMS.Application.Interfaces;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/business")]
[Authorize]
public class BusinessController : ControllerBase
{
    private readonly IBusinessService _svc;
    private readonly UserManager<ApplicationUser> _users;
    private readonly AppDbContext _db;
    public BusinessController(IBusinessService svc, UserManager<ApplicationUser> users, AppDbContext db) { _svc = svc; _users = users; _db = db; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var p = await _svc.GetProfileAsync(await CurrentBusinessIdAsync());
        return p == null ? NotFound() : Ok(p);
    }

    [HttpPost("profile")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> CreateProfile([FromBody] UpsertBusinessProfileRequest r) => Ok(await _svc.UpsertProfileAsync(r, await CurrentBusinessIdAsync()));

    [HttpPut("profile")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpsertBusinessProfileRequest r) => Ok(await _svc.UpsertProfileAsync(r, await CurrentBusinessIdAsync()));

    [HttpPost("profile/logo")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> UploadLogo(IFormFile file)
    {
        try { return Ok(new { url = await _svc.UploadLogoAsync(file.OpenReadStream(), file.FileName, file.ContentType, file.Length) }); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings() => Ok(await _svc.GetSettingsAsync(await CurrentBusinessIdAsync()));

    [HttpPut("settings")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> UpdateSettings([FromBody] UpdateBusinessSettingsRequest r) => Ok(await _svc.UpdateSettingsAsync(r, await CurrentBusinessIdAsync()));

    [HttpGet("invoice-settings")]
    public async Task<IActionResult> GetInvoiceSettings() => Ok(await _svc.GetInvoiceSettingsAsync());

    [HttpPut("invoice-settings")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> UpdateInvoiceSettings([FromBody] UpdateInvoiceSettingsRequest r) => Ok(await _svc.UpdateInvoiceSettingsAsync(r));

    [HttpPost("profile/{id:guid}/approve")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> ApproveBusiness(Guid id)
    {
        var profile = await _db.BusinessProfiles.FirstOrDefaultAsync(b => b.Id == id);
        if (profile == null) return NotFound();
        profile.Status = BusinessStatus.Active;
        profile.IsActive = true;

        var owner = await _db.Users.FirstOrDefaultAsync(u => u.BusinessProfileId == id);
        if (owner != null) owner.IsActive = true;

        await _db.SaveChangesAsync();
        return Ok(new { id, status = profile.Status.ToString() });
    }
}
