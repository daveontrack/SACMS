using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Inventory;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/inventory")]
[Authorize]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _svc;
    private readonly IApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public InventoryController(IInventoryService svc, IApplicationDbContext db, UserManager<ApplicationUser> users) { _svc = svc; _db = db; _users = users; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }
    [HttpGet("transactions")]
    public async Task<IActionResult> Transactions([FromQuery] PagedQuery q, [FromQuery] Guid? productId) => Ok(await _svc.GetTransactionsAsync(q, productId, await CurrentBusinessIdAsync()));

    [HttpGet("products/{productId:guid}/history")]
    public async Task<IActionResult> History(Guid productId)
    {
        var product = await _db.Products.FindAsync(productId);
        if (product == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && product.BranchId.HasValue)
        {
            var branch = await _db.Branches.FindAsync(product.BranchId.Value);
            if (branch?.BusinessProfileId != bid.Value) return Forbid();
        }
        return Ok(await _svc.GetProductHistoryAsync(productId, bid));
    }

    [HttpPost("adjustments")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Adjust([FromBody] StockAdjustmentRequest r)
    {
        var product = await _db.Products.FindAsync(r.ProductId);
        if (product == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && product.BranchId.HasValue)
        {
            var branch = await _db.Branches.FindAsync(product.BranchId.Value);
            if (branch?.BusinessProfileId != bid.Value) return Forbid();
        }
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _svc.AdjustAsync(r, userId, bid);
        return NoContent();
    }

    [HttpPost("transfers")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Transfer([FromBody] StockTransferRequest r)
    {
        var product = await _db.Products.FindAsync(r.ProductId);
        if (product == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && product.BranchId.HasValue)
        {
            var branch = await _db.Branches.FindAsync(product.BranchId.Value);
            if (branch?.BusinessProfileId != bid.Value) return Forbid();
        }
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _svc.TransferAsync(r, userId, bid);
        return NoContent();
    }
}
