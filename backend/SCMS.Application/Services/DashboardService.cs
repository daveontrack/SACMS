using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Dashboard;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IApplicationDbContext _db;
    public DashboardService(IApplicationDbContext db) { _db = db; }

    public async Task<DashboardSummaryDto> GetSummaryAsync(Guid? branchId = null, Guid? businessId = null)
    {
        var sales = _db.Sales.Include(s => s.Customer).Where(s => s.Status == SaleStatus.Completed);
        if (branchId.HasValue) sales = sales.Where(s => s.BranchId == branchId);
        if (businessId.HasValue) sales = sales.Where(s => (s.Customer != null && s.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == s.BranchId && b.BusinessProfileId == businessId.Value));
        var now = DateTime.UtcNow;
        var today = now.Date;
        var weekStart = today.AddDays(-(int)today.DayOfWeek);
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var yearStart = new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var totalSales = await sales.SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
        var todaySales = await sales.Where(s => s.SaleDate >= today).SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
        var weekSales = await sales.Where(s => s.SaleDate >= weekStart).SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
        var monthSales = await sales.Where(s => s.SaleDate >= monthStart).SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
        var yearSales = await sales.Where(s => s.SaleDate >= yearStart).SumAsync(s => (decimal?)s.TotalAmount) ?? 0;

        // gross profit: revenue - COGS (purchase price * qty)
        var saleItemsQuery = _db.SaleItems.Include(si => si.Product).Include(si => si.Sale).ThenInclude(s => s.Customer).Where(si => si.Sale.Status == SaleStatus.Completed);
        if (businessId.HasValue) saleItemsQuery = saleItemsQuery.Where(si => (si.Sale.Customer != null && si.Sale.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == si.Sale.BranchId && b.BusinessProfileId == businessId.Value));
        var saleItems = await saleItemsQuery.ToListAsync();
        var cogs = saleItems.Sum(si => si.Quantity * (si.Product?.PurchasePrice ?? 0));
        var grossProfit = totalSales - cogs;

        var custQ = _db.Customers.Where(c => !c.IsDeleted);
        var prodQ = _db.Products.Where(p => !p.IsDeleted);
        if (businessId.HasValue) { custQ = custQ.Where(c => c.BusinessProfileId == businessId.Value); prodQ = prodQ.Where(p => p.BusinessProfileId == businessId.Value); }
        var totalCustomers = await custQ.CountAsync();
        var totalProducts = await prodQ.CountAsync();
        var outstanding = await custQ.SumAsync(c => (decimal?)c.OutstandingBalance) ?? 0;
        var expQ = _db.Expenses.AsQueryable();
        if (businessId.HasValue) expQ = expQ.Where(e => e.BranchId == null || _db.Branches.Any(b => b.Id == e.BranchId && b.BusinessProfileId == businessId.Value));
        var expenses = await expQ.SumAsync(e => (decimal?)e.Amount) ?? 0;
        var lowStock = await prodQ.CountAsync(p => p.StockQuantity <= p.MinStock);
        var recentCount = await sales.Where(s => s.SaleDate >= today.AddDays(-7)).CountAsync();

        return new DashboardSummaryDto
        {
            TotalSales = totalSales, TodaySales = todaySales, WeeklySales = weekSales, MonthlySales = monthSales,
            AnnualSales = yearSales, TotalRevenue = totalSales, EstimatedGrossProfit = grossProfit,
            TotalCustomers = totalCustomers, TotalProducts = totalProducts, OutstandingBalances = outstanding,
            TotalExpenses = expenses, LowStockCount = lowStock, RecentSalesCount = recentCount
        };
    }

    public async Task<List<ChartPoint>> GetMonthlySalesAsync(int year, Guid? businessId = null)
    {
        var q = _db.Sales.Include(s => s.Customer).Where(s => s.Status == SaleStatus.Completed && s.SaleDate.Year == year);
        if (businessId.HasValue) q = q.Where(s => (s.Customer != null && s.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == s.BranchId && b.BusinessProfileId == businessId.Value));
        var data = await q
            .GroupBy(s => s.SaleDate.Month)
            .Select(g => new { Month = g.Key, Total = g.Sum(s => s.TotalAmount) })
            .ToListAsync();
        var months = System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.AbbreviatedMonthNames;
        var result = new List<ChartPoint>();
        for (int m = 1; m <= 12; m++)
        {
            var d = data.FirstOrDefault(x => x.Month == m);
            result.Add(new ChartPoint { Label = months[m - 1], Value = d?.Total ?? 0 });
        }
        return result;
    }

    public async Task<List<CategorySalesDto>> GetSalesByCategoryAsync(Guid? businessId = null)
    {
        var q = _db.SaleItems.Include(si => si.Product).ThenInclude(p => p.Category).Include(si => si.Sale).ThenInclude(s => s.Customer).Where(si => si.Sale.Status == SaleStatus.Completed);
        if (businessId.HasValue) q = q.Where(si => (si.Sale.Customer != null && si.Sale.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == si.Sale.BranchId && b.BusinessProfileId == businessId.Value));
        var items = await q.ToListAsync();
        return items.GroupBy(si => si.Product?.Category?.Name ?? "Uncategorized")
            .Select(g => new CategorySalesDto { Category = g.Key, Amount = g.Sum(x => x.Total) }).ToList();
    }

    public async Task<List<PaymentMethodDto>> GetPaymentMethodDistributionAsync(Guid? businessId = null)
    {
        var q = _db.Payments.Where(p => p.Type == TransactionType.CustomerPayment);
        if (businessId.HasValue) q = q.Where(p => (p.Customer != null && p.Customer.BusinessProfileId == businessId.Value) || (p.Supplier != null && p.Supplier.BusinessProfileId == businessId.Value));
        var items = await q.ToListAsync();
        return items.GroupBy(p => p.Method.ToString())
            .Select(g => new PaymentMethodDto { Method = g.Key, Amount = g.Sum(x => x.Amount) }).ToList();
    }

    public async Task<List<TopProductDto>> GetTopProductsAsync(int top = 5, Guid? businessId = null)
    {
        var q = _db.SaleItems.Include(si => si.Product).Include(si => si.Sale).ThenInclude(s => s.Customer).Where(si => si.Sale.Status == SaleStatus.Completed);
        if (businessId.HasValue) q = q.Where(si => (si.Sale.Customer != null && si.Sale.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == si.Sale.BranchId && b.BusinessProfileId == businessId.Value));
        var items = await q.ToListAsync();
        return items.GroupBy(si => new { si.ProductId, Name = si.Product?.Name ?? "" })
            .Select(g => new TopProductDto { ProductId = g.Key.ProductId, Name = g.Key.Name, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.Total) })
            .OrderByDescending(x => x.Revenue).Take(top).ToList();
    }

    public async Task<List<SalespersonPerfDto>> GetSalespersonPerformanceAsync(Guid? businessId = null)
    {
        var q = _db.Sales.Include(s => s.Customer).Where(s => s.Status == SaleStatus.Completed);
        if (businessId.HasValue) q = q.Where(s => (s.Customer != null && s.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == s.BranchId && b.BusinessProfileId == businessId.Value));
        var sales = await q.ToListAsync();
        // name lookup
        var userIds = sales.Select(s => s.SalespersonId).Distinct().ToList();
        // We don't have user names here; return id string as name placeholder
        return sales.GroupBy(s => s.SalespersonId)
            .Select(g => new SalespersonPerfDto { UserId = g.Key, Name = g.Key.ToString()[..8], TotalSales = g.Sum(x => x.TotalAmount), Count = g.Count() }).ToList();
    }

    public async Task<List<CustomerGrowthDto>> GetCustomerGrowthAsync(int year, Guid? businessId = null)
    {
        var q = _db.Customers.Where(c => c.RegistrationDate.Year == year);
        if (businessId.HasValue) q = q.Where(c => c.BusinessProfileId == businessId.Value);
        var data = await q.GroupBy(c => c.RegistrationDate.Month).Select(g => new { Month = g.Key, Count = g.Count() }).ToListAsync();
        var months = System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.AbbreviatedMonthNames;
        var result = new List<CustomerGrowthDto>();
        for (int m = 1; m <= 12; m++)
        {
            var d = data.FirstOrDefault(x => x.Month == m);
            result.Add(new CustomerGrowthDto { Month = months[m - 1], Count = d?.Count ?? 0 });
        }
        return result;
    }
}
