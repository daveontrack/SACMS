using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace SCMS.API.Controllers;

public class TransferRequest { public Guid FromId { get; set; } public Guid ToId { get; set; } public decimal Amount { get; set; } public string? Reference { get; set; } }

[ApiController]
[Route("api/v1/cashbank")]
[Authorize]
public class CashBankController : ControllerBase
{
    private readonly ICashBankService _svc;
    private readonly UserManager<ApplicationUser> _users;
    public CashBankController(ICashBankService svc, UserManager<ApplicationUser> users) { _svc = svc; _users = users; }

    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        if (roles.Contains("SuperAdmin")) return null;
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var u = await _users.FindByIdAsync(userId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _svc.GetAllAsync(await CurrentBusinessIdAsync()));

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> Create([FromBody] CreateCashBankAccountRequest r) => Ok(await _svc.CreateAsync(r, await CurrentBusinessIdAsync()));

    [HttpGet("{id}/transactions")]
    public async Task<IActionResult> Transactions(Guid id) => Ok(await _svc.GetTransactionsAsync(id));

    [HttpPost("{id}/transactions")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> Record(Guid id, [FromBody] CreateCashBankTransactionRequest r) => Ok(await _svc.RecordAsync(id, r));

    [HttpPost("transactions/{id}/reconcile")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> Reconcile(Guid id) { await _svc.ReconcileAsync(id); return NoContent(); }

    [HttpPost("transfer")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> Transfer([FromBody] TransferRequest r) { await _svc.TransferAsync(r.FromId, r.ToId, r.Amount, r.Reference); return NoContent(); }

    [HttpGet("{id}/balance")]
    public async Task<IActionResult> Balance(Guid id) => Ok(await _svc.GetBalanceAsync(id));

    [HttpGet("{id}/reconciliations")]
    public async Task<IActionResult> Reconciliations(Guid id) => Ok(await _svc.GetReconciliationsAsync(id));

    [HttpPost("{id}/reconciliations")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> CreateReconciliation(Guid id, [FromBody] CreateReconciliationRequest r) => Ok(await _svc.CreateReconciliationAsync(id, r));
}