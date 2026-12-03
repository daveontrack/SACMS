using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SCMS.Application.DTOs.Dashboard;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _svc;
    private readonly UserManager<ApplicationUser> _users;
    public DashboardController(IDashboardService svc, UserManager<ApplicationUser> users) { _svc = svc; _users = users; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] Guid? branchId) => Ok(await _svc.GetSummaryAsync(branchId, await CurrentBusinessIdAsync()));
    [HttpGet("sales/monthly")]
    public async Task<IActionResult> MonthlySales([FromQuery] int year = 0) => Ok(await _svc.GetMonthlySalesAsync(year == 0 ? DateTime.UtcNow.Year : year, await CurrentBusinessIdAsync()));
    [HttpGet("sales/by-category")]
    public async Task<IActionResult> ByCategory() => Ok(await _svc.GetSalesByCategoryAsync(await CurrentBusinessIdAsync()));
    [HttpGet("payments/methods")]
    public async Task<IActionResult> PaymentMethods() => Ok(await _svc.GetPaymentMethodDistributionAsync(await CurrentBusinessIdAsync()));
    [HttpGet("top-products")]
    public async Task<IActionResult> TopProducts([FromQuery] int top = 5) => Ok(await _svc.GetTopProductsAsync(top, await CurrentBusinessIdAsync()));
    [HttpGet("salespeople")]
    public async Task<IActionResult> Salespeople() => Ok(await _svc.GetSalespersonPerformanceAsync(await CurrentBusinessIdAsync()));
    [HttpGet("customers/growth")]
    public async Task<IActionResult> CustomerGrowth([FromQuery] int year = 0) => Ok(await _svc.GetCustomerGrowthAsync(year == 0 ? DateTime.UtcNow.Year : year, await CurrentBusinessIdAsync()));
}
