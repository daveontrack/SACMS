using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Reports;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class ReportService : IReportService
{
    private readonly IApplicationDbContext _db;
    public ReportService(IApplicationDbContext db) { _db = db; }

    public async Task<List<SalesReportRow>> SalesReportAsync(DateRangeQuery q, Guid? businessId = null)
    {
        var query = _db.Sales.Include(s => s.Customer).AsQueryable();
        if (q.From.HasValue) query = query.Where(s => s.SaleDate >= q.From.Value);
        if (q.To.HasValue) query = query.Where(s => s.SaleDate <= q.To.Value);
        if (businessId.HasValue) query = query.Where(s => (s.Customer != null && s.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == s.BranchId && b.BusinessProfileId == businessId.Value));
        var items = await query.OrderByDescending(s => s.SaleDate).ToListAsync();
        return items.Select(s => new SalesReportRow { InvoiceNumber = s.InvoiceNumber, SaleDate = s.SaleDate, CustomerName = s.Customer?.FullName, TotalAmount = s.TotalAmount, PaidAmount = s.PaidAmount, Status = s.Status.ToString() }).ToList();
    }

    public async Task<List<CustomerReportRow>> CustomerReportAsync(DateRangeQuery q, Guid? businessId = null)
    {
        var cq = _db.Customers.Where(c => !c.IsDeleted);
        if (businessId.HasValue) cq = cq.Where(c => c.BusinessProfileId == businessId.Value);
        var customers = await cq.ToListAsync();
        var result = new List<CustomerReportRow>();
        foreach (var c in customers)
        {
            var purchases = await _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == SaleStatus.Completed).SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
            result.Add(new CustomerReportRow { CustomerId = c.Id, FullName = c.FullName, Phone = c.Phone, OutstandingBalance = c.OutstandingBalance, TotalPurchases = purchases, RegistrationDate = c.RegistrationDate });
        }
        return result;
    }

    public async Task<List<ProductReportRow>> ProductReportAsync(DateRangeQuery q, Guid? businessId = null)
    {
        var pq = _db.Products.Include(p => p.Category).Where(p => !p.IsDeleted);
        if (businessId.HasValue) pq = pq.Where(p => p.BusinessProfileId == businessId.Value);
        var products = await pq.ToListAsync();
        var result = new List<ProductReportRow>();
        foreach (var p in products)
        {
            var items = _db.SaleItems.Where(si => si.ProductId == p.Id && si.Sale.Status == SaleStatus.Completed);
            var soldQty = await items.SumAsync(si => (decimal?)si.Quantity) ?? 0;
            var revenue = await items.SumAsync(si => (decimal?)si.Total) ?? 0;
            result.Add(new ProductReportRow { ProductId = p.Id, Name = p.Name, Category = p.Category?.Name, StockQuantity = p.StockQuantity, SoldQuantity = soldQty, Revenue = revenue });
        }
        return result;
    }

    public async Task<List<InventoryReportRow>> InventoryReportAsync(Guid? businessId = null)
    {
        var pq = _db.Products.Where(p => !p.IsDeleted);
        if (businessId.HasValue) pq = pq.Where(p => p.BusinessProfileId == businessId.Value);
        var products = await pq.ToListAsync();
        return products.Select(p => new InventoryReportRow { ProductId = p.Id, Name = p.Name, StockQuantity = p.StockQuantity, MinStock = p.MinStock, UnitPrice = p.SellingPrice, Value = p.StockQuantity * p.SellingPrice }).ToList();
    }

    public async Task<FinancialSummaryDto> FinancialSummaryAsync(DateRangeQuery q, Guid? businessId = null)
    {
        var salesQ = _db.Sales.Include(s => s.Customer).Where(s => s.Status == SaleStatus.Completed);
        if (q.From.HasValue) salesQ = salesQ.Where(s => s.SaleDate >= q.From.Value);
        if (q.To.HasValue) salesQ = salesQ.Where(s => s.SaleDate <= q.To.Value);
        if (businessId.HasValue) salesQ = salesQ.Where(s => (s.Customer != null && s.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == s.BranchId && b.BusinessProfileId == businessId.Value));
        var revenue = await salesQ.SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
        var cashReceived = await salesQ.SumAsync(s => (decimal?)s.PaidAmount) ?? 0;

        var expQ = _db.Expenses.AsQueryable();
        if (q.From.HasValue) expQ = expQ.Where(e => e.ExpenseDate >= q.From.Value);
        if (q.To.HasValue) expQ = expQ.Where(e => e.ExpenseDate <= q.To.Value);
        if (businessId.HasValue) expQ = expQ.Where(e => e.BranchId == null || _db.Branches.Any(b => b.Id == e.BranchId && b.BusinessProfileId == businessId.Value));
        var expenses = await expQ.SumAsync(e => (decimal?)e.Amount) ?? 0;

        var siQ = _db.SaleItems.Include(si => si.Product).Include(si => si.Sale).ThenInclude(s => s.Customer).Where(si => si.Sale.Status == SaleStatus.Completed);
        if (businessId.HasValue) siQ = siQ.Where(si => (si.Sale.Customer != null && si.Sale.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == si.Sale.BranchId && b.BusinessProfileId == businessId.Value));
        var saleItems = await siQ.ToListAsync();
        var cogs = saleItems.Sum(si => si.Quantity * (si.Product?.PurchasePrice ?? 0));

        var custQ2 = _db.Customers.AsQueryable();
        var supQ2 = _db.Suppliers.AsQueryable();
        if (businessId.HasValue) { custQ2 = custQ2.Where(c => c.BusinessProfileId == businessId.Value); supQ2 = supQ2.Where(s => s.BusinessProfileId == businessId.Value); }
        var receivables = await custQ2.SumAsync(c => (decimal?)c.OutstandingBalance) ?? 0;
        var payables = await supQ2.SumAsync(s => (decimal?)s.OutstandingBalance) ?? 0;

        return new FinancialSummaryDto
        {
            TotalRevenue = revenue, TotalExpenses = expenses, CostOfGoodsSold = cogs,
            GrossProfit = revenue - cogs, NetProfit = revenue - cogs - expenses,
            TotalReceivables = receivables, TotalPayables = payables, CashReceived = cashReceived
        };
    }
}
