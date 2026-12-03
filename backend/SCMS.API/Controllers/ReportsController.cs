using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public ReportsController(AppDbContext db, UserManager<ApplicationUser> users) { _db = db; _users = users; }

    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        if (roles.Contains("SuperAdmin")) return null;
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var u = await _users.FindByIdAsync(userId.ToString());
        return u?.BusinessProfileId;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] Guid? branchId)
    {
        var bid = await CurrentBusinessIdAsync();
        var sales = _db.Sales.AsQueryable();
        var expenses = _db.Expenses.AsQueryable();
        if (bid.HasValue) { sales = sales.Where(s => s.BusinessProfileId == bid.Value); expenses = expenses.Where(e => e.BusinessProfileId == bid.Value); }
        if (from.HasValue) { sales = sales.Where(s => s.SaleDate >= from.Value); expenses = expenses.Where(e => e.ExpenseDate >= from.Value); }
        if (to.HasValue) { sales = sales.Where(s => s.SaleDate <= to.Value); expenses = expenses.Where(e => e.ExpenseDate <= to.Value); }
        if (branchId.HasValue) { sales = sales.Where(s => s.BranchId == branchId.Value); expenses = expenses.Where(e => e.BranchId == branchId.Value); }
        var totalSales = await sales.SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
        var totalExpenses = await expenses.SumAsync(e => (decimal?)e.Amount) ?? 0;
        var lowStock = await _db.Products.CountAsync(p => (bid == null || p.BusinessProfileId == bid) && p.StockQuantity <= p.MinStock);
        var customers = await _db.Customers.CountAsync(c => bid == null || c.BusinessProfileId == bid);
        return Ok(new { totalSales, totalExpenses, lowStock, customers, netProfit = totalSales - totalExpenses });
    }

    [HttpGet("sales/by-branch")]
    public async Task<IActionResult> SalesByBranch()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Sales.AsQueryable();
        if (bid.HasValue) q = q.Where(s => s.BusinessProfileId == bid.Value);
        var data = await q.GroupBy(s => s.BranchId).Select(g => new { BranchId = g.Key, Total = g.Sum(s => s.TotalAmount), Count = g.Count() }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("sales/by-product")]
    public async Task<IActionResult> SalesByProduct()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.SaleItems.Include(si => si.Sale).AsQueryable();
        if (bid.HasValue) q = q.Where(si => si.Sale.BusinessProfileId == bid.Value);
        var data = await q.GroupBy(si => si.ProductId).Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity), Total = g.Sum(x => x.Total) }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("customers/aging")]
    public async Task<IActionResult> CustomerAging()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Customers.AsQueryable();
        if (bid.HasValue) q = q.Where(c => c.BusinessProfileId == bid.Value);
        var data = await q.Select(c => new { c.Id, c.FullName, c.OutstandingBalance }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("expenses/summary")]
    public async Task<IActionResult> ExpenseSummary()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Expenses.AsQueryable();
        if (bid.HasValue) q = q.Where(e => e.BusinessProfileId == bid.Value);
        var data = await q.GroupBy(e => e.Category).Select(g => new { Category = g.Key.ToString(), Total = g.Sum(e => e.Amount), Count = g.Count() }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("sales/by-salesperson")]
    public async Task<IActionResult> SalesBySalesperson()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Sales.AsQueryable();
        if (bid.HasValue) q = q.Where(s => s.BusinessProfileId == bid.Value);
        var data = await q.GroupBy(s => s.SalespersonId).Select(g => new { SalespersonId = g.Key, Total = g.Sum(s => s.TotalAmount), Count = g.Count(), Discount = g.Sum(s => s.DiscountAmount), Tax = g.Sum(s => s.TaxAmount) }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("sales/by-payment-method")]
    public async Task<IActionResult> SalesByPaymentMethod()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Payments.Where(p => p.SaleId != null).AsQueryable();
        if (bid.HasValue) q = q.Where(p => p.Sale!.BusinessProfileId == bid.Value);
        var data = await q.GroupBy(p => p.Method).Select(g => new { Method = g.Key.ToString(), Total = g.Sum(p => p.Amount), Count = g.Count() }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("inventory/movements")]
    public async Task<IActionResult> InventoryMovements()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.InventoryTransactions.Include(t => t.Product).AsQueryable();
        if (bid.HasValue) q = q.Where(t => t.Product.BusinessProfileId == bid.Value);
        var data = await q.OrderByDescending(t => t.TransactionDate).Take(200).Select(t => new { t.Id, t.ProductId, Type = t.Type.ToString(), t.Quantity, t.BalanceAfter, t.TransactionDate, t.Reference }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("sales/by-customer")]
    public async Task<IActionResult> SalesByCustomer()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Sales.AsQueryable();
        if (bid.HasValue) q = q.Where(s => s.BusinessProfileId == bid.Value);
        var data = await q.GroupBy(s => s.CustomerId).Select(g => new { CustomerId = g.Key, Total = g.Sum(s => s.TotalAmount), Count = g.Count() }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("sales/summary")]
    public async Task<IActionResult> SalesSummary([FromQuery] string period = "month", [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null, [FromQuery] Guid? branchId = null)
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Sales.AsQueryable();
        if (bid.HasValue) q = q.Where(s => s.BusinessProfileId == bid.Value);
        if (from.HasValue) q = q.Where(s => s.SaleDate >= from.Value);
        if (to.HasValue) q = q.Where(s => s.SaleDate <= to.Value);
        if (branchId.HasValue) q = q.Where(s => s.BranchId == branchId.Value);
        var sales = await q.ToListAsync();
        var groups = period switch
        {
            "day" => sales.GroupBy(s => s.SaleDate.Date),
            "week" => sales.GroupBy(s => s.SaleDate.Date.AddDays(-(int)s.SaleDate.DayOfWeek)),
            "year" => sales.GroupBy(s => new DateTime(s.SaleDate.Year, 1, 1)),
            _ => sales.GroupBy(s => new DateTime(s.SaleDate.Year, s.SaleDate.Month, 1))
        };
        var data = groups.Select(g => new { Period = g.Key, Total = g.Sum(s => s.TotalAmount), Count = g.Count(), Discount = g.Sum(s => s.DiscountAmount), Tax = g.Sum(s => s.TaxAmount) }).OrderBy(x => x.Period).ToList();
        return Ok(data);
    }

    [HttpGet("sales/export/csv")]
    public async Task<IActionResult> ExportSalesCsv([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Sales.AsQueryable();
        if (bid.HasValue) q = q.Where(s => s.BusinessProfileId == bid.Value);
        if (from.HasValue) q = q.Where(s => s.SaleDate >= from.Value);
        if (to.HasValue) q = q.Where(s => s.SaleDate <= to.Value);
        var list = await q.OrderBy(s => s.SaleDate).ToListAsync();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("InvoiceNumber,SaleDate,CustomerId,Subtotal,Discount,Tax,Total,Paid,Status");
        foreach (var s in list)
        {
            sb.AppendLine($"{s.InvoiceNumber},{s.SaleDate:yyyy-MM-dd},{s.CustomerId},{s.Subtotal},{s.DiscountAmount},{s.TaxAmount},{s.TotalAmount},{s.PaidAmount},{s.Status}");
        }
        return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "sales.csv");
    }

    [HttpGet("inventory/valuation")]
    public async Task<IActionResult> InventoryValuation()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Products.AsQueryable();
        if (bid.HasValue) q = q.Where(p => p.BusinessProfileId == bid.Value);
        var total = await q.SumAsync(p => (decimal?)(p.StockQuantity * p.PurchasePrice)) ?? 0;
        return Ok(new { total });
    }

    [HttpGet("sales/by-category")]
    public async Task<IActionResult> SalesByCategory()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.SaleItems.Include(si => si.Sale).Include(si => si.Product).ThenInclude(p => p!.Category).AsQueryable();
        if (bid.HasValue) q = q.Where(si => si.Sale.BusinessProfileId == bid.Value);
        var data = await q.GroupBy(si => si.Product!.CategoryId).Select(g => new { CategoryId = g.Key, Total = g.Sum(x => x.Total), Quantity = g.Sum(x => x.Quantity) }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("customers/summary")]
    public async Task<IActionResult> CustomersSummary()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Customers.AsQueryable();
        if (bid.HasValue) q = q.Where(c => c.BusinessProfileId == bid.Value);
        var total = await q.CountAsync();
        var active = await q.CountAsync(c => c.IsActive);
        var top = await q.OrderByDescending(c => c.OutstandingBalance).Take(10).Select(c => new { c.Id, c.FullName, c.OutstandingBalance }).ToListAsync();
        return Ok(new { total, active, top });
    }

    [HttpGet("suppliers/summary")]
    public async Task<IActionResult> SuppliersSummary()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Suppliers.AsQueryable();
        if (bid.HasValue) q = q.Where(s => s.BusinessProfileId == bid.Value);
        var total = await q.CountAsync();
        var top = await q.OrderByDescending(s => s.OutstandingBalance).Take(10).Select(s => new { s.Id, s.SupplierName, s.OutstandingBalance }).ToListAsync();
        return Ok(new { total, top });
    }

    [HttpGet("customers/{id}/purchases")]
    public async Task<IActionResult> CustomerPurchases(Guid id)
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Sales.Where(s => s.CustomerId == id);
        if (bid.HasValue) q = q.Where(s => s.BusinessProfileId == bid.Value);
        return Ok(await q.OrderByDescending(s => s.SaleDate).ToListAsync());
    }

    [HttpGet("suppliers/{id}/purchases")]
    public async Task<IActionResult> SupplierPurchases(Guid id)
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Purchases.Where(p => p.SupplierId == id);
        if (bid.HasValue) q = q.Where(p => p.BusinessProfileId == bid.Value);
        return Ok(await q.OrderByDescending(p => p.PurchaseDate).ToListAsync());
    }

    [HttpGet("expenses/by-status")]
    public async Task<IActionResult> ExpensesByStatus()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Expenses.AsQueryable();
        if (bid.HasValue) q = q.Where(e => e.BusinessProfileId == bid.Value);
        var data = await q.GroupBy(e => e.Status).Select(g => new { Status = g.Key.ToString(), Total = g.Sum(e => e.Amount), Count = g.Count() }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("expenses/by-branch")]
    public async Task<IActionResult> ExpensesByBranch()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Expenses.AsQueryable();
        if (bid.HasValue) q = q.Where(e => e.BusinessProfileId == bid.Value);
        var data = await q.GroupBy(e => e.BranchId).Select(g => new { BranchId = g.Key, Total = g.Sum(e => e.Amount), Count = g.Count() }).ToListAsync();
        return Ok(data);
    }

    [HttpGet("inventory/low-stock")]
    public async Task<IActionResult> LowStock()
    {
        var bid = await CurrentBusinessIdAsync();
        var q = _db.Products.Where(p => p.StockQuantity <= p.MinStock);
        if (bid.HasValue) q = q.Where(p => p.BusinessProfileId == bid.Value);
        return Ok(await q.Select(p => new { p.Id, p.Name, p.Sku, p.StockQuantity, ReorderLevel = p.MinStock }).ToListAsync());
    }
}