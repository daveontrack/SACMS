using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Sales;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class SaleService : ISaleService
{
    private readonly IApplicationDbContext _db;
    private readonly IAccountingService? _acct;
    private readonly INotificationService? _notif;
    private readonly IAuditService? _audit;
    private readonly IOutboxService? _outbox;
    public SaleService(IApplicationDbContext db, IAccountingService? acct = null, INotificationService? notif = null, IAuditService? audit = null, IOutboxService? outbox = null) { _db = db; _acct = acct; _notif = notif; _audit = audit; _outbox = outbox; }

    private static string GenInvoice() => "INV-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");

    public async Task<PagedResult<SaleDto>> GetPagedAsync(PagedQuery query, Guid? customerId = null, Guid? businessId = null)
    {
        var q = _db.Sales.Include(s => s.Customer).Include(s => s.Items).ThenInclude(i => i.Product).AsQueryable();
        if (customerId.HasValue) q = q.Where(s => s.CustomerId == customerId);
        if (businessId.HasValue) q = q.Where(s => (s.Customer != null && s.Customer.BusinessProfileId == businessId.Value) || _db.Branches.Any(b => b.Id == s.BranchId && b.BusinessProfileId == businessId.Value));
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search;
            q = q.Where(x => x.InvoiceNumber.Contains(s));
        }
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var items = await q.OrderByDescending(s => s.SaleDate).Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<SaleDto> { Items = items.Select(Map).ToList(), TotalCount = total, Page = page, PageSize = size };
    }

    public async Task<SaleDto?> GetByIdAsync(Guid id)
    {
        var s = await _db.Sales.Include(x => x.Customer).Include(x => x.Items).ThenInclude(i => i.Product).FirstOrDefaultAsync(x => x.Id == id);
        return s == null ? null : Map(s);
    }

    public Task<SaleDto> CheckoutAsync(CreateSaleRequest r, Guid salespersonId, Guid? businessId = null, bool discountAuthorized = false)
        => _db.Database.CreateExecutionStrategy().ExecuteAsync(() => CheckoutInternalAsync(r, salespersonId, businessId, discountAuthorized));

    private async Task<SaleDto> CheckoutInternalAsync(CreateSaleRequest r, Guid salespersonId, Guid? businessId, bool discountAuthorized)
    {
        if (r.Items == null || r.Items.Count == 0) throw new InvalidOperationException("Sale must have at least one item");
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        try { tx = await _db.Database.BeginTransactionAsync(); } catch (InvalidOperationException) { }

        // Concurrency-safe: load products with tracking
        var productIds = r.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

        // Business ownership validation
        if (businessId.HasValue)
        {
            foreach (var kv in products)
            {
                if (kv.Value.BusinessProfileId.HasValue && kv.Value.BusinessProfileId.Value != businessId.Value)
                    throw new InvalidOperationException("Product does not belong to this business");
            }
            if (r.BranchId.HasValue)
            {
                var branch = await _db.Branches.FindAsync(r.BranchId.Value);
                if (branch != null && branch.BusinessProfileId.HasValue && branch.BusinessProfileId.Value != businessId.Value)
                    throw new InvalidOperationException("Branch does not belong to this business");
            }
            if (r.CustomerId.HasValue)
            {
                var cust = await _db.Customers.FindAsync(r.CustomerId.Value);
                if (cust != null && cust.BusinessProfileId.HasValue && cust.BusinessProfileId.Value != businessId.Value)
                    throw new InvalidOperationException("Customer does not belong to this business");
            }
        }

        // Validate stock
        foreach (var it in r.Items)
        {
            if (!products.TryGetValue(it.ProductId, out var prod)) throw new KeyNotFoundException("Product not found");
            if (prod.StockQuantity < it.Quantity) throw new InvalidOperationException($"Insufficient stock for {prod.Name}");
        }

        var sale = new Sale
        {
            InvoiceNumber = GenInvoice(), BusinessProfileId = businessId, CustomerId = r.CustomerId, BranchId = r.BranchId,
            SalespersonId = salespersonId, SaleDate = DateTime.UtcNow, DiscountAmount = 0,
            Notes = r.Notes, Status = SaleStatus.Completed
        };

        // Load business tax settings
        var settingsQuery = _db.BusinessSettings.AsQueryable();
        if (businessId.HasValue) settingsQuery = settingsQuery.Where(s => s.BusinessProfileId == businessId.Value);
        var settings = await settingsQuery.ToListAsync();
        string GetSetting(string key, string def) => settings.FirstOrDefault(s => s.Key == key)?.Value ?? def;
        var vatEnabled = (GetSetting("vat_enabled", "true")).ToLower() == "true";
        var businessTaxRate = decimal.TryParse(GetSetting("tax_rate", "15"), out var tr) ? tr : 15m;
        var taxInclusive = (GetSetting("tax_inclusive", "false")).ToLower() == "true";

        decimal subtotal = 0;
        decimal taxTotal = 0;
        foreach (var it in r.Items)
        {
            var prod = products[it.ProductId];
            var unitPrice = it.UnitPrice ?? prod.SellingPrice;
            var lineSubtotal = unitPrice * it.Quantity - it.Discount;
            decimal taxRate = 0;
            if (vatEnabled && prod.IsTaxable)
            {
                if (prod.TaxOverrideRate.HasValue) taxRate = prod.TaxOverrideRate.Value;
                else if (prod.TaxRate > 0) taxRate = prod.TaxRate;
                else taxRate = businessTaxRate;
            }
            decimal tax;
            decimal lineTotal;
            if (taxInclusive && taxRate > 0)
            {
                tax = Math.Round(lineSubtotal - (lineSubtotal / (1 + taxRate / 100m)), 2);
                lineTotal = lineSubtotal;
            }
            else
            {
                tax = Math.Round(lineSubtotal * taxRate / 100m, 2);
                lineTotal = lineSubtotal + tax;
            }
            sale.Items.Add(new SaleItem
            {
                ProductId = it.ProductId, ProductName = prod.Name, ProductSku = prod.Sku, Quantity = it.Quantity, UnitPrice = unitPrice,
                Discount = it.Discount, TaxAmount = tax, AppliedTaxRate = taxRate, TaxableAmount = lineSubtotal, TaxInclusive = taxInclusive, Total = lineTotal
            });
            subtotal += lineSubtotal;
            taxTotal += tax;

            // Deduct stock
            prod.StockQuantity -= it.Quantity;
            prod.UpdatedAt = DateTime.UtcNow;
            _db.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductId = prod.Id, Type = InventoryTransactionType.Sale, Quantity = -it.Quantity,
                BalanceAfter = prod.StockQuantity, Reference = sale.InvoiceNumber, CreatedById = salespersonId
            });
        }
        // Discount calculation
        decimal discountAmount = r.DiscountAmount;
        if (r.DiscountType == 1 && r.DiscountValue > 0)
        {
            discountAmount = Math.Round(subtotal * r.DiscountValue / 100m, 2);
        }
        else if (r.DiscountType == 0 && r.DiscountValue > 0)
        {
            discountAmount = r.DiscountValue;
        }
        if (discountAmount < 0) discountAmount = 0;
        if (discountAmount > subtotal + taxTotal) discountAmount = subtotal + taxTotal;

        // Authorization check via threshold
        var maxPct = decimal.TryParse(GetSetting("max_discount_percent", "100"), out var mp) ? mp : 100m;
        var maxAmt = decimal.TryParse(GetSetting("max_discount_amount", "0"), out var ma) ? ma : 0m;
        var discountPct = subtotal > 0 ? discountAmount / subtotal * 100m : 0;
        var requiresApproval = (maxPct < 100m && discountPct > maxPct) || (maxAmt > 0 && discountAmount > maxAmt);
        if (requiresApproval && !discountAuthorized)
            throw new UnauthorizedAccessException("Discount exceeds authorized threshold");

        sale.DiscountType = r.DiscountType;
        sale.DiscountValue = r.DiscountValue > 0 ? r.DiscountValue : r.DiscountAmount;
        sale.DiscountAmount = discountAmount;
        if (discountAmount > 0 && (requiresApproval || discountAuthorized))
        {
            sale.DiscountApprovedById = salespersonId;
            sale.DiscountApprovedAt = DateTime.UtcNow;
        }
        sale.Subtotal = subtotal;
        sale.TaxAmount = taxTotal;
        sale.TotalAmount = subtotal + taxTotal - discountAmount;
        if (r.IsCredit)
        {
            sale.PaidAmount = 0;
            sale.PaymentStatus = PaymentStatus.Unpaid;
        }
        else
        {
            var paid = r.PaidAmount > 0 ? r.PaidAmount : sale.TotalAmount;
            sale.PaidAmount = paid;
            sale.PaymentStatus = paid >= sale.TotalAmount ? PaymentStatus.Paid : PaymentStatus.PartiallyPaid;
        }

        _db.Sales.Add(sale);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new InvalidOperationException("Concurrent checkout conflict: stock changed"); }

        // Payment record
        if (!r.IsCredit && sale.PaidAmount > 0)
        {
            _db.Payments.Add(new Payment
            {
                PaymentNumber = "PAY-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),
                CustomerId = r.CustomerId, SaleId = sale.Id, Amount = sale.PaidAmount,
                Method = r.PaymentMethod, Type = TransactionType.CustomerPayment, RecordedById = salespersonId
            });
        }

        // Customer balance
        if (r.CustomerId.HasValue)
        {
            var cust = await _db.Customers.FindAsync(r.CustomerId.Value);
            if (cust != null)
            {
                var outstanding = sale.TotalAmount - sale.PaidAmount;
                cust.OutstandingBalance += outstanding;
                cust.UpdatedAt = DateTime.UtcNow;
            }
        }

        // Enqueue the notification event in the same unit of work as the sale so it
        // commits or rolls back atomically. No independent SaveChanges here.
        if (_outbox != null)
        {
            await _outbox.EnqueueAsync("SaleCompleted", $"sale-completed-{sale.Id}-{salespersonId}", salespersonId, "Sale completed", $"Invoice {sale.InvoiceNumber}", businessId, "Sale", sale.Id);
        }
        await _db.SaveChangesAsync();
        if (_audit != null)
        {
            await _audit.LogAsync(salespersonId, businessId, r.BranchId, "SaleCompleted", "Sale", sale.Id.ToString());
        }
        if (_acct != null)
        {
            try { await _acct.PostSaleJournalAsync(sale.Id, salespersonId, businessId); }
            catch { if (tx != null) await tx.RollbackAsync(); throw; }
        }
        if (tx != null) await tx.CommitAsync();
        return (await GetByIdAsync(sale.Id))!;
    }

    public async Task<object> GetStatisticsAsync(Guid? businessId, DateTime? from, DateTime? to, Guid? branchId)
    {
        var q = _db.Sales.Include(s => s.Items).AsQueryable();
        if (businessId.HasValue) q = q.Where(s => s.BusinessProfileId == businessId.Value || (s.BranchId.HasValue && _db.Branches.Any(b => b.Id == s.BranchId.Value && b.BusinessProfileId == businessId.Value)));
        if (branchId.HasValue) q = q.Where(s => s.BranchId == branchId.Value);
        if (from.HasValue) q = q.Where(s => s.SaleDate >= from.Value);
        if (to.HasValue) q = q.Where(s => s.SaleDate <= to.Value);
        var sales = await q.ToListAsync();
        var today = DateTime.UtcNow.Date;
        var todaySales = sales.Where(s => s.SaleDate.Date == today).ToList();
        var topProducts = sales.SelectMany(s => s.Items).GroupBy(i => i.ProductId).Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.Total) }).OrderByDescending(x => x.Revenue).Take(10).ToList();
        var byBranch = sales.GroupBy(s => s.BranchId).Select(g => new { BranchId = g.Key, Count = g.Count(), Revenue = g.Sum(x => x.TotalAmount) }).ToList();
        var bySalesperson = sales.GroupBy(s => s.SalespersonId).Select(g => new { SalespersonId = g.Key, Count = g.Count(), Revenue = g.Sum(x => x.TotalAmount) }).ToList();
        return new
        {
            TodayCount = todaySales.Count,
            TodayRevenue = todaySales.Sum(s => s.TotalAmount),
            TotalSales = sales.Count,
            TotalRevenue = sales.Sum(s => s.TotalAmount),
            CompletedSales = sales.Count(s => s.Status == SaleStatus.Completed),
            PendingSales = sales.Count(s => s.PaymentStatus != PaymentStatus.Paid),
            TotalDiscounts = sales.Sum(s => s.DiscountAmount),
            VatCollected = sales.Sum(s => s.TaxAmount),
            OutstandingBalances = _db.Customers.Sum(c => c.OutstandingBalance),
            TopProducts = topProducts,
            ByBranch = byBranch,
            BySalesperson = bySalesperson
        };
    }

    public async Task CancelAsync(Guid id, Guid userId)
    {
        var sale = await _db.Sales.Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == id) ?? throw new KeyNotFoundException();
        if (sale.Status == SaleStatus.Cancelled) return;
        // Restore stock
        foreach (var it in sale.Items)
        {
            var prod = await _db.Products.FindAsync(it.ProductId);
            if (prod != null)
            {
                prod.StockQuantity += it.Quantity;
                prod.UpdatedAt = DateTime.UtcNow;
                _db.InventoryTransactions.Add(new InventoryTransaction { ProductId = prod.Id, Type = InventoryTransactionType.Adjustment, Quantity = it.Quantity, BalanceAfter = prod.StockQuantity, Reference = sale.InvoiceNumber, Notes = "Sale cancelled", CreatedById = userId });
            }
        }
        // Reverse customer balance
        if (sale.CustomerId.HasValue)
        {
            var cust = await _db.Customers.FindAsync(sale.CustomerId.Value);
            if (cust != null)
            {
                var outstanding = sale.TotalAmount - sale.PaidAmount;
                cust.OutstandingBalance -= outstanding;
                cust.UpdatedAt = DateTime.UtcNow;
            }
        }
        sale.Status = SaleStatus.Cancelled;
        sale.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<List<SaleDto>> GetByCustomerAsync(Guid customerId)
    {
        var items = await _db.Sales.Include(s => s.Customer).Include(s => s.Items).ThenInclude(i => i.Product).Where(s => s.CustomerId == customerId).OrderByDescending(s => s.SaleDate).ToListAsync();
        return items.Select(Map).ToList();
    }

    private static SaleDto Map(Sale s) => new()
    {
        Id = s.Id, InvoiceNumber = s.InvoiceNumber, CustomerId = s.CustomerId, CustomerName = s.Customer?.FullName,
        BranchId = s.BranchId, SalespersonId = s.SalespersonId, SaleDate = s.SaleDate, Subtotal = s.Subtotal,
        DiscountAmount = s.DiscountAmount, TaxAmount = s.TaxAmount, TotalAmount = s.TotalAmount, PaidAmount = s.PaidAmount,
        PaymentStatus = s.PaymentStatus, Status = s.Status, Notes = s.Notes,
        Items = s.Items.Select(i => new SaleItemDto { ProductId = i.ProductId, ProductName = i.ProductName ?? i.Product?.Name, ProductSku = i.ProductSku ?? i.Product?.Sku, Quantity = i.Quantity, UnitPrice = i.UnitPrice, Discount = i.Discount, TaxAmount = i.TaxAmount, AppliedTaxRate = i.AppliedTaxRate, TaxableAmount = i.TaxableAmount, TaxInclusive = i.TaxInclusive, Total = i.Total }).ToList()
    };
}
