using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Sales;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/sales")]
[Authorize]
public class SalesController : ControllerBase
{
    private readonly ISaleService _svc;
    private readonly IApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public SalesController(ISaleService svc, IApplicationDbContext db, UserManager<ApplicationUser> users) { _svc = svc; _db = db; _users = users; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] PagedQuery q, [FromQuery] Guid? customerId) => Ok(await _svc.GetPagedAsync(q, customerId, await CurrentBusinessIdAsync()));
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var sale = await _db.Sales.Include(s => s.Customer).FirstOrDefaultAsync(s => s.Id == id);
        if (sale == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue)
        {
            var branch = sale.BranchId.HasValue ? await _db.Branches.FindAsync(sale.BranchId.Value) : null;
            if (sale.Customer?.BusinessProfileId != bid.Value && branch?.BusinessProfileId != bid.Value) return Forbid();
        }
        var r = await _svc.GetByIdAsync(id);
        return r == null ? NotFound() : Ok(r);
    }
    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> ByCustomer(Guid customerId) => Ok(await _svc.GetByCustomerAsync(customerId));
    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,SalesManager,Salesperson,Accountant")]
    public async Task<IActionResult> Checkout([FromBody] CreateSaleRequest r)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var bid = await CurrentBusinessIdAsync();
        var roles = CurrentRoles;
        var discountAuthorized = roles.Contains("SuperAdmin") || roles.Contains("BusinessOwner") || roles.Contains("Manager");
        return Ok(await _svc.CheckoutAsync(r, userId, bid, discountAuthorized));
    }
    [HttpGet("{id:guid}/invoice")]
    public async Task<IActionResult> Invoice(Guid id) => Ok(await _svc.GetByIdAsync(id));

    [HttpGet("{id:guid}/receipt")]
    public async Task<IActionResult> Receipt(Guid id) => Ok(await _svc.GetByIdAsync(id));

    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] Guid? branchId) => Ok(await _svc.GetStatisticsAsync(await CurrentBusinessIdAsync(), from, to, branchId));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var sale = await _db.Sales.Include(s => s.Customer).FirstOrDefaultAsync(s => s.Id == id);
        if (sale == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue)
        {
            var branch = sale.BranchId.HasValue ? await _db.Branches.FindAsync(sale.BranchId.Value) : null;
            if (sale.Customer?.BusinessProfileId != bid.Value && branch?.BusinessProfileId != bid.Value) return Forbid();
        }
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _svc.CancelAsync(id, userId);
        return NoContent();
    }
}
