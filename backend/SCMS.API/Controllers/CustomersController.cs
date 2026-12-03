using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Customers;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/customers")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _svc;
    private readonly IBranchService _branches;
    private readonly UserManager<ApplicationUser> _users;
    public CustomersController(ICustomerService svc, IBranchService branches, UserManager<ApplicationUser> users) { _svc = svc; _branches = branches; _users = users; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private bool IsPrivileged => CurrentRoles.Contains("SuperAdmin") || CurrentRoles.Contains("BusinessOwner");
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }

    private async Task<List<Guid>?> AllowedBranchIdsAsync()
    {
        if (IsPrivileged) return null;
        return await _branches.GetAllowedBranchIdsAsync(CurrentUserId, CurrentRoles);
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] PagedQuery q, [FromQuery] string? type, [FromQuery] string? region, [FromQuery] bool? active, [FromQuery] bool? hasBalance)
        => Ok(await _svc.GetPagedAsync(q, type, region, active, hasBalance, await AllowedBranchIdsAsync(), await CurrentBusinessIdAsync()));

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string term) => Ok(await _svc.SearchAsync(term));

    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics() => Ok(await _svc.GetStatisticsAsync(await AllowedBranchIdsAsync(), await CurrentBusinessIdAsync()));

    private async Task<IActionResult?> EnsureCustomerAccess(Guid id)
    {
        var c = await _svc.GetByIdAsync(id);
        if (c == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && c.BusinessProfileId != bid.Value) return Forbid();
        return null;
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var err = await EnsureCustomerAccess(id); if (err != null) return err;
        var r = await _svc.GetByIdAsync(id);
        return r == null ? NotFound() : Ok(r);
    }

    [HttpGet("{id:guid}/balance")]
    public async Task<IActionResult> Balance(Guid id)
    {
        var err = await EnsureCustomerAccess(id); if (err != null) return err;
        return Ok(await _svc.GetBalanceAsync(id));
    }

    [HttpGet("{id:guid}/transactions")]
    public async Task<IActionResult> Transactions(Guid id)
    {
        var err = await EnsureCustomerAccess(id); if (err != null) return err;
        return Ok(await _svc.GetTransactionsAsync(id));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,SalesManager,Salesperson")]
    public async Task<IActionResult> Create([FromBody] CreateCustomerRequest r)
    {
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue) r.BusinessProfileId = bid.Value;
        return Ok(await _svc.CreateAsync(r));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,SalesManager,Salesperson")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerRequest r)
    {
        var err = await EnsureCustomerAccess(id); if (err != null) return err;
        return Ok(await _svc.UpdateAsync(id, r));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> SetStatus(Guid id, [FromQuery] bool isActive)
    {
        var err = await EnsureCustomerAccess(id); if (err != null) return err;
        try { await _svc.SetStatusAsync(id, isActive); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var err = await EnsureCustomerAccess(id); if (err != null) return err;
        await _svc.DeleteAsync(id); return NoContent();
    }
}
