using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Expenses;
using SCMS.Application.Interfaces;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/expenses")]
[Authorize]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _svc;
    private readonly UserManager<ApplicationUser> _users;
    public ExpensesController(IExpenseService svc, UserManager<ApplicationUser> users) { _svc = svc; _users = users; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] PagedQuery q, [FromQuery] ExpenseStatus? status, [FromQuery] ExpenseCategory? category, [FromQuery] Guid? branchId)
        => Ok(await _svc.GetPagedAsync(q, await CurrentBusinessIdAsync(), status, category, branchId));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var e = await _svc.GetByIdAsync(id);
        return e == null ? NotFound() : Ok(e);
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,Accountant")]
    public async Task<IActionResult> Create([FromBody] CreateExpenseRequest r)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var bid = await CurrentBusinessIdAsync();
        return Ok(await _svc.CreateAsync(r, userId, bid));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,Accountant")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateExpenseRequest r)
        => Ok(await _svc.UpdateAsync(id, r));

    [HttpPost("{id:guid}/submit")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,Accountant")]
    public async Task<IActionResult> Submit(Guid id)
    {
        await _svc.SubmitAsync(id, CurrentUserId);
        return NoContent();
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Approve(Guid id)
    {
        await _svc.ApproveAsync(id, CurrentUserId);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] string? reason)
    {
        await _svc.RejectAsync(id, CurrentUserId, reason);
        return NoContent();
    }

    [HttpPost("{id:guid}/pay")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,Accountant")]
    public async Task<IActionResult> Pay(Guid id, [FromBody] PayExpenseRequest r)
    {
        await _svc.PayAsync(id, r, CurrentUserId);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        await _svc.CancelAsync(id, CurrentUserId);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _svc.DeleteAsync(id);
        return NoContent();
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories() => Ok(await _svc.GetCategoriesAsync(await CurrentBusinessIdAsync()));

    [HttpPost("categories")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> CreateCategory([FromBody] CreateExpenseCategoryRequest r)
        => Ok(await _svc.CreateCategoryAsync(r, await CurrentBusinessIdAsync()));

    [HttpPut("categories/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpdateExpenseCategoryRequest r)
    {
        await _svc.UpdateCategoryAsync(id, r);
        return NoContent();
    }

    [HttpDelete("categories/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        await _svc.DeleteCategoryAsync(id);
        return NoContent();
    }

    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] Guid? branchId)
        => Ok(await _svc.GetStatisticsAsync(await CurrentBusinessIdAsync(), from, to, branchId));

    [HttpGet("export/csv")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,Accountant")]
    public async Task<IActionResult> ExportCsv([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] Guid? branchId, [FromQuery] ExpenseStatus? status, [FromQuery] ExpenseCategory? category)
    {
        var q = new PagedQuery { Page = 1, PageSize = 10000 };
        var res = await _svc.GetPagedAsync(q, await CurrentBusinessIdAsync(), status, category, branchId);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("ExpenseNumber,Title,Category,Amount,PaidAmount,Status,Date,Branch");
        foreach (var e in res.Items)
        {
            sb.AppendLine($"{e.ExpenseNumber},\"{e.Title}\",{e.Category},{e.Amount},{e.PaidAmount},{e.Status},{e.ExpenseDate:yyyy-MM-dd},{e.BranchId}");
        }
        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", "expenses.csv");
    }

    [HttpPost("{id:guid}/receipt")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager,Accountant")]
    public async Task<IActionResult> UploadReceipt(Guid id, IFormFile uploadedFile)
    {
        var e = await _svc.GetByIdAsync(id);
        if (e == null) return NotFound();
        if (uploadedFile == null || uploadedFile.Length == 0) return BadRequest(new { message = "No file" });
        var allowed = new[] { "application/pdf", "image/jpeg", "image/png", "image/webp" };
        if (!allowed.Contains(uploadedFile.ContentType.ToLowerInvariant())) return BadRequest(new { message = "Invalid file type" });
        if (uploadedFile.Length > 5 * 1024 * 1024) return BadRequest(new { message = "File too large (max 5MB)" });
        var ext = Path.GetExtension(uploadedFile.FileName).ToLowerInvariant();
        if (ext is not (".pdf" or ".jpg" or ".jpeg" or ".png" or ".webp")) return BadRequest(new { message = "Invalid extension" });
        var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "expenses");
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid()}{ext}";
        var path = Path.Combine(dir, name);
        using (var fs = System.IO.File.Create(path)) await uploadedFile.CopyToAsync(fs);
        // update expense receipt url via service? add direct db update
        // Use reflection? Instead add method to service. For now update via _svc? no. We'll add UpdateReceiptUrl by reusing UpdateAsync? Add new service method.
        await _svc.SetReceiptUrlAsync(id, $"/uploads/expenses/{name}");
        return Ok(new { url = $"/uploads/expenses/{name}" });
    }
}