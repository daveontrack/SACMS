using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Payments;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/payments")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _svc;
    private readonly ISupplierService _suppliers;
    private readonly ICustomerService _customers;
    private readonly UserManager<ApplicationUser> _users;
    public PaymentsController(IPaymentService svc, ISupplierService suppliers, ICustomerService customers, UserManager<ApplicationUser> users)
    { _svc = svc; _suppliers = suppliers; _customers = customers; _users = users; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] PagedQuery q) => Ok(await _svc.GetPagedAsync(q));
    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> ByCustomer(Guid customerId)
    {
        var cust = await _customers.GetByIdAsync(customerId);
        if (cust == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && cust.BusinessProfileId != bid.Value) return Forbid();
        return Ok(await _svc.GetByCustomerAsync(customerId));
    }
    [HttpGet("supplier/{supplierId:guid}")]
    public async Task<IActionResult> BySupplier(Guid supplierId)
    {
        var sup = await _suppliers.GetByIdAsync(supplierId);
        if (sup == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && sup.BusinessProfileId != bid.Value) return Forbid();
        return Ok(await _svc.GetBySupplierAsync(supplierId));
    }
    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,Accountant")]
    public async Task<IActionResult> Create([FromBody] CreatePaymentRequest r)
    {
        var bid = await CurrentBusinessIdAsync();
        if (r.SupplierId.HasValue)
        {
            var sup = await _suppliers.GetByIdAsync(r.SupplierId.Value);
            if (sup == null) return NotFound();
            if (bid.HasValue && sup.BusinessProfileId != bid.Value) return Forbid();
        }
        if (r.CustomerId.HasValue)
        {
            var cust = await _customers.GetByIdAsync(r.CustomerId.Value);
            if (cust == null) return NotFound();
            if (bid.HasValue && cust.BusinessProfileId != bid.Value) return Forbid();
        }
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _svc.CreateAsync(r, userId));
    }
}
