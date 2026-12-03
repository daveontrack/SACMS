using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/accounting")]
[Authorize]
public class AccountingController : ControllerBase
{
    private readonly IAccountingService _svc;
    private readonly UserManager<ApplicationUser> _users;
    public AccountingController(IAccountingService svc, UserManager<ApplicationUser> users) { _svc = svc; _users = users; }

    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        if (roles.Contains("SuperAdmin")) return null;
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var u = await _users.FindByIdAsync(userId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet("accounts")]
    public async Task<IActionResult> Accounts() => Ok(await _svc.GetAccountsAsync(await CurrentBusinessIdAsync()));

    [HttpPost("accounts")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountRequest r) => Ok(await _svc.CreateAccountAsync(r, await CurrentBusinessIdAsync()));

    [HttpPut("accounts/{id}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> UpdateAccount(Guid id, [FromBody] CreateAccountRequest r) => Ok(await _svc.UpdateAccountAsync(id, r, await CurrentBusinessIdAsync()));

    [HttpDelete("accounts/{id}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> DeleteAccount(Guid id) { await _svc.DeleteAccountAsync(id, await CurrentBusinessIdAsync()); return NoContent(); }

    [HttpPost("accounts/seed")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner")]
    public async Task<IActionResult> Seed() { await _svc.SeedDefaultAccountsAsync(await CurrentBusinessIdAsync()); return NoContent(); }

    [HttpGet("periods")]
    public async Task<IActionResult> Periods() => Ok(await _svc.GetPeriodsAsync(await CurrentBusinessIdAsync()));

    [HttpPost("periods")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> CreatePeriod([FromBody] CreateFinancialPeriodRequest r) => Ok(await _svc.CreatePeriodAsync(r, await CurrentBusinessIdAsync()));

    [HttpPost("periods/{id}/close")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> ClosePeriod(Guid id) { await _svc.ClosePeriodAsync(id); return NoContent(); }

    [HttpGet("journal")]
    public async Task<IActionResult> Journal() => Ok(await _svc.GetJournalEntriesAsync(await CurrentBusinessIdAsync()));

    [HttpPost("journal")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> CreateJournal([FromBody] CreateJournalEntryRequest r)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _svc.CreateJournalEntryAsync(r, userId, await CurrentBusinessIdAsync()));
    }

    [HttpGet("trial-balance")]
    public async Task<IActionResult> TrialBalance() => Ok(await _svc.TrialBalanceAsync(await CurrentBusinessIdAsync()));

    [HttpGet("profit-loss")]
    public async Task<IActionResult> ProfitLoss([FromQuery] DateTime? from, [FromQuery] DateTime? to) => Ok(await _svc.ProfitAndLossAsync(await CurrentBusinessIdAsync(), from, to));

    [HttpGet("balance-sheet")]
    public async Task<IActionResult> BalanceSheet([FromQuery] DateTime? asOf) => Ok(await _svc.BalanceSheetAsync(await CurrentBusinessIdAsync(), asOf));

    [HttpPost("post/sale/{saleId}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Accountant")]
    public async Task<IActionResult> PostSale(Guid saleId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _svc.PostSaleJournalAsync(saleId, userId, await CurrentBusinessIdAsync());
        return NoContent();
    }
}