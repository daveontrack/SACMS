using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Purchases;
using SCMS.Domain.Enums;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/purchases")]
[Authorize]
public class PurchasesController : ControllerBase
{
    private readonly IPurchaseService _svc;
    private readonly ISupplierService _suppliers;
    private readonly UserManager<ApplicationUser> _users;
    public PurchasesController(IPurchaseService svc, ISupplierService suppliers, UserManager<ApplicationUser> users) { _svc = svc; _suppliers = suppliers; _users = users; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] PagedQuery q, [FromQuery] Guid? supplierId) => Ok(await _svc.GetPagedAsync(q, supplierId));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var p = await _svc.GetByIdAsync(id);
        if (p == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue)
        {
            var sup = await _suppliers.GetByIdAsync(p.SupplierId);
            if (sup == null || sup.BusinessProfileId != bid.Value) return Forbid();
        }
        return Ok(p);
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Create([FromBody] CreatePurchaseRequest r)
    {
        var sup = await _suppliers.GetByIdAsync(r.SupplierId);
        if (sup == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && sup.BusinessProfileId != bid.Value) return Forbid();
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _svc.CreateAsync(r, userId, bid));
    }

    [HttpPost("{id:guid}/receive")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Receive([FromBody] ReceivePurchaseRequest r)
    {
        var p = await _svc.GetByIdAsync(r.PurchaseId);
        if (p == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue)
        {
            var sup = await _suppliers.GetByIdAsync(p.SupplierId);
            if (sup == null || sup.BusinessProfileId != bid.Value) return Forbid();
        }
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _svc.ReceiveAsync(r, userId));
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Approve(Guid id)
    {
        var p = await _svc.GetByIdAsync(id);
        if (p == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue)
        {
            var sup = await _suppliers.GetByIdAsync(p.SupplierId);
            if (sup == null || sup.BusinessProfileId != bid.Value) return Forbid();
        }
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _svc.ApproveAsync(id, userId);
        return NoContent();
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Status(Guid id, [FromBody] PurchaseStatus status)
    {
        // only cancel supported via status patch
        if (status == PurchaseStatus.Cancelled)
        {
            var p = await _svc.GetByIdAsync(id);
            if (p == null) return NotFound();
            var bid = await CurrentBusinessIdAsync();
            if (bid.HasValue)
            {
                var sup = await _suppliers.GetByIdAsync(p.SupplierId);
                if (sup == null || sup.BusinessProfileId != bid.Value) return Forbid();
            }
            await _svc.CancelAsync(id);
            return NoContent();
        }
        return BadRequest();
    }

    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics()
    {
        var all = await _svc.GetPagedAsync(new SCMS.Application.DTOs.Common.PagedQuery { PageSize = 1000 }, null);
        var total = all.TotalCount;
        var received = all.Items.Count(x => x.Status == PurchaseStatus.Received);
        var pending = all.Items.Count(x => x.Status == PurchaseStatus.Pending || x.Status == PurchaseStatus.Draft || x.Status == PurchaseStatus.Approved);
        var totalValue = all.Items.Sum(x => x.TotalAmount);
        return Ok(new { total, received, pending, totalValue });
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var p = await _svc.GetByIdAsync(id);
        if (p == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue)
        {
            var sup = await _suppliers.GetByIdAsync(p.SupplierId);
            if (sup == null || sup.BusinessProfileId != bid.Value) return Forbid();
        }
        await _svc.CancelAsync(id);
        return NoContent();
    }
}