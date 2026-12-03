using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Returns;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/returns")]
[Authorize]
public class ReturnsController : ControllerBase
{
    private readonly IReturnService _svc;
    private readonly UserManager<ApplicationUser> _users;
    public ReturnsController(IReturnService svc, UserManager<ApplicationUser> users) { _svc = svc; _users = users; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] PagedQuery q, [FromQuery] Guid? businessId) => Ok(await _svc.GetPagedAsync(q, businessId ?? await CurrentBusinessIdAsync()));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var r = await _svc.GetByIdAsync(id);
        return r == null ? NotFound() : Ok(r);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReturnRequest r)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var bid = await CurrentBusinessIdAsync();
        return Ok(await _svc.CreateAsync(r, userId, bid));
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Approve(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try { await _svc.ApproveAsync(id, userId); }
        catch (InvalidOperationException e) when (e.Message.Contains("Concurrency") || e.Message.Contains("conflict")) { return Conflict(new { message = e.Message }); }
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] string? notes)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _svc.RejectAsync(id, userId, notes);
        return NoContent();
    }

    [HttpPost("{id:guid}/receive")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Receive(Guid id, [FromBody] List<ReceiveReturnItem> items)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try { await _svc.ReceiveAsync(id, items, userId); }
        catch (InvalidOperationException e) when (e.Message.Contains("Concurrency") || e.Message.Contains("conflict")) { return Conflict(new { message = e.Message }); }
        return NoContent();
    }

    [HttpPost("{id:guid}/refunds")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,Accountant")]
    public async Task<IActionResult> Refund(Guid id, [FromBody] CreateRefundRequest r)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try { await _svc.RefundAsync(id, r, userId); }
        catch (InvalidOperationException e) when (e.Message.Contains("Concurrency") || e.Message.Contains("conflict")) { return Conflict(new { message = e.Message }); }
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _svc.CancelAsync(id, userId);
        return NoContent();
    }

    [HttpGet("eligibility/{saleId:guid}")]
    public async Task<IActionResult> Eligibility(Guid saleId) => Ok(await _svc.GetEligibilityAsync(saleId));
}