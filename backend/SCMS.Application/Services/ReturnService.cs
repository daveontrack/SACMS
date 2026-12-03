using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Returns;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class ReturnService : IReturnService
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService? _audit;
    private readonly IOutboxService? _outbox;
    public ReturnService(IApplicationDbContext db, IAuditService? audit = null, IOutboxService? outbox = null) { _db = db; _audit = audit; _outbox = outbox; }

    public async Task<PagedResult<ReturnDto>> GetPagedAsync(PagedQuery query, Guid? businessId = null)
    {
        var q = _db.Returns.Include(r => r.Sale).Include(r => r.Items).AsQueryable();
        if (businessId.HasValue) q = q.Where(r => r.BusinessProfileId == businessId.Value || (r.Sale != null && r.Sale.BranchId.HasValue && _db.Branches.Any(b => b.Id == r.Sale.BranchId.Value && b.BusinessProfileId == businessId.Value)));
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var items = await q.OrderByDescending(r => r.ReturnDate).Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<ReturnDto> { Items = items.Select(Map).ToList(), TotalCount = total, Page = page, PageSize = size };
    }

    public async Task<ReturnDto?> GetByIdAsync(Guid id)
    {
        var r = await _db.Returns.Include(x => x.Sale).Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        return r == null ? null : Map(r);
    }

    public async Task<ReturnDto> CreateAsync(CreateReturnRequest r, Guid userId, Guid? businessId = null)
    {
        var sale = await _db.Sales.Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == r.SaleId) ?? throw new KeyNotFoundException("Sale not found");
        if (sale.Status == SaleStatus.Cancelled) throw new InvalidOperationException("Cannot return cancelled sale");
        // business isolation
        if (businessId.HasValue)
        {
            var branch = sale.BranchId.HasValue ? await _db.Branches.FindAsync(sale.BranchId.Value) : null;
            if (sale.Customer?.BusinessProfileId != businessId.Value && branch?.BusinessProfileId != businessId.Value)
                throw new InvalidOperationException("Sale does not belong to this business");
        }

        // previously returned quantities
        var prevReturns = await _db.Returns.Include(x => x.Items).Where(x => x.SaleId == sale.Id && x.Status != ReturnStatus.Cancelled && x.Status != ReturnStatus.Rejected).ToListAsync();
        var returnedBySaleItem = prevReturns.SelectMany(x => x.Items).GroupBy(i => i.SaleItemId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

        var ret = new Return
        {
            ReturnNumber = "RET-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),
            SaleId = sale.Id,
            BusinessProfileId = businessId ?? sale.Customer?.BusinessProfileId,
            BranchId = sale.BranchId,
            CustomerId = sale.CustomerId,
            ReturnDate = DateTime.UtcNow,
            Reason = r.Reason,
            Status = ReturnStatus.Pending,
            RequestedById = userId,
            RefundAmount = r.RefundAmount
        };
        decimal subtotal = 0; decimal taxTotal = 0;
        foreach (var ri in r.Items)
        {
            var saleItem = sale.Items.FirstOrDefault(si => si.Id == ri.SaleItemId) ?? throw new KeyNotFoundException("Sale item not found");
            var alreadyReturned = returnedBySaleItem.TryGetValue(saleItem.Id, out var ar) ? ar : 0;
            var eligible = saleItem.Quantity - alreadyReturned;
            if (ri.Quantity <= 0) throw new InvalidOperationException("Invalid quantity");
            if (ri.Quantity > eligible) throw new InvalidOperationException("Return quantity exceeds eligible quantity");

            var lineSubtotal = saleItem.UnitPrice * ri.Quantity - (saleItem.Discount * ri.Quantity / saleItem.Quantity);
            var tax = Math.Round(lineSubtotal * saleItem.AppliedTaxRate / 100m, 2);
            var line = new ReturnItem
            {
                SaleItemId = saleItem.Id,
                ProductId = saleItem.ProductId,
                ProductName = saleItem.ProductName,
                Quantity = ri.Quantity,
                UnitPrice = saleItem.UnitPrice,
                Discount = saleItem.Discount * ri.Quantity / saleItem.Quantity,
                AppliedTaxRate = saleItem.AppliedTaxRate,
                TaxableAmount = lineSubtotal,
                TaxAmount = tax,
                Total = lineSubtotal + tax,
                RefundAmount = lineSubtotal + tax,
                Condition = ri.Condition,
                RestockDecision = ri.Condition == ReturnCondition.Restockable ? RestockDecision.PendingInspection : RestockDecision.DoNotRestock
            };
            ret.Items.Add(line);
            subtotal += lineSubtotal;
            taxTotal += tax;
        }
        ret.Subtotal = subtotal;
        ret.TaxAmount = taxTotal;
        ret.TotalAmount = subtotal + taxTotal;
        ret.RefundableAmount = ret.TotalAmount;
        _db.Returns.Add(ret);
        await _db.SaveChangesAsync();
        var loaded = await _db.Returns.Include(x => x.Sale).Include(x => x.Items).FirstAsync(x => x.Id == ret.Id);
        return Map(loaded);
    }

    public Task ApproveAsync(Guid id, Guid userId)
        => _db.Database.CreateExecutionStrategy().ExecuteAsync(() => ApproveInternalAsync(id, userId));

    private async Task ApproveInternalAsync(Guid id, Guid userId)
    {
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        try { tx = await _db.Database.BeginTransactionAsync(); } catch (InvalidOperationException) { }
        try
        {
        var ret = await _db.Returns.Include(r => r.Items).Include(r => r.Sale).FirstOrDefaultAsync(r => r.Id == id) ?? throw new KeyNotFoundException();
        if (ret.Status != ReturnStatus.Pending && ret.Status != ReturnStatus.PendingApproval && ret.Status != ReturnStatus.Draft)
            throw new InvalidOperationException("Cannot approve in current status");
        // recalculate eligibility inside transaction
        var prevReturns = await _db.Returns.Include(x => x.Items).Where(x => x.SaleId == ret.SaleId && x.Id != ret.Id && x.Status != ReturnStatus.Cancelled && x.Status != ReturnStatus.Rejected).ToListAsync();
        var returnedBySaleItem = prevReturns.SelectMany(x => x.Items).GroupBy(i => i.SaleItemId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        foreach (var item in ret.Items)
        {
            var saleItem = await _db.SaleItems.FindAsync(item.SaleItemId);
            if (saleItem == null) throw new KeyNotFoundException("Sale item not found");
            var already = returnedBySaleItem.TryGetValue(item.SaleItemId, out var ar) ? ar : 0;
            if (item.Quantity > saleItem.Quantity - already)
                throw new InvalidOperationException("Return quantity exceeds eligible quantity");
        }
        ret.Status = ReturnStatus.Approved;
        ret.ApprovedById = userId;
        ret.ApprovedAt = DateTime.UtcNow;
        ret.UpdatedAt = DateTime.UtcNow;
        if (_outbox != null)
            await _outbox.EnqueueAsync("ReturnApproved", $"return-approved-{ret.Id}", userId, "Return approved", $"Return {ret.ReturnNumber}", ret.BusinessProfileId, "Return", ret.Id);
        await _db.SaveChangesAsync();
        if (_audit != null)
            await _audit.LogAsync(userId, ret.BusinessProfileId, ret.BranchId, "ReturnApproved", "Return", ret.Id.ToString());
        if (tx != null) await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException) { if (tx != null) await tx.RollbackAsync(); throw new InvalidOperationException("Concurrency conflict"); }
    }

    public async Task RejectAsync(Guid id, Guid userId, string? notes = null)
    {
        var ret = await _db.Returns.FindAsync(id) ?? throw new KeyNotFoundException();
        if (ret.Status == ReturnStatus.Completed || ret.Status == ReturnStatus.Cancelled) throw new InvalidOperationException("Cannot reject");
        ret.Status = ReturnStatus.Rejected;
        ret.Notes = notes ?? ret.Notes;
        ret.UpdatedAt = DateTime.UtcNow;
        if (_outbox != null)
            await _outbox.EnqueueAsync("ReturnRejected", $"return-rejected-{ret.Id}", userId, "Return rejected", $"Return {ret.ReturnNumber}", ret.BusinessProfileId, "Return", ret.Id);
        await _db.SaveChangesAsync();
        if (_audit != null)
            await _audit.LogAsync(userId, ret.BusinessProfileId, ret.BranchId, "ReturnRejected", "Return", ret.Id.ToString());
    }

    public Task ReceiveAsync(Guid id, List<ReceiveReturnItem> items, Guid userId)
        => _db.Database.CreateExecutionStrategy().ExecuteAsync(() => ReceiveInternalAsync(id, items, userId));

    private async Task ReceiveInternalAsync(Guid id, List<ReceiveReturnItem> items, Guid userId)
    {
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        try { tx = await _db.Database.BeginTransactionAsync(); } catch (InvalidOperationException) { }
        try
        {
        var ret = await _db.Returns.Include(r => r.Items).Include(r => r.Sale).FirstOrDefaultAsync(r => r.Id == id) ?? throw new KeyNotFoundException();
        if (ret.Status != ReturnStatus.Approved && ret.Status != ReturnStatus.PartiallyProcessed)
            throw new InvalidOperationException("Return must be approved before receiving");
        foreach (var ri in items)
        {
            var item = ret.Items.FirstOrDefault(x => x.Id == ri.ReturnItemId) ?? throw new KeyNotFoundException("Item not found");
            if (ri.Quantity <= 0) continue;
            var remaining = item.Quantity - item.QuantityReceived;
            if (ri.Quantity > remaining) throw new InvalidOperationException("Over-receive");
            item.QuantityReceived += ri.Quantity;
            item.Condition = ri.Condition;
            item.RestockDecision = ri.RestockDecision;
            if (ri.RestockDecision == RestockDecision.Restock && (ri.Condition == ReturnCondition.Restockable))
            {
                var prod = await _db.Products.FindAsync(item.ProductId);
                if (prod != null)
                {
                    prod.StockQuantity += ri.Quantity;
                    prod.UpdatedAt = DateTime.UtcNow;
                    _db.InventoryTransactions.Add(new InventoryTransaction { ProductId = prod.Id, Type = InventoryTransactionType.Return, Quantity = ri.Quantity, BalanceAfter = prod.StockQuantity, Reference = ret.ReturnNumber, CreatedById = userId, BranchId = ret.BranchId });
                }
            }
        }
        var allReceived = ret.Items.All(i => i.QuantityReceived >= i.Quantity);
        ret.Status = allReceived ? ReturnStatus.Completed : ReturnStatus.PartiallyProcessed;
        ret.UpdatedAt = DateTime.UtcNow;
        if (_outbox != null)
            await _outbox.EnqueueAsync("ReturnReceived", $"return-received-{ret.Id}-{ret.Status}", userId, "Return received", $"Return {ret.ReturnNumber}", ret.BusinessProfileId, "Return", ret.Id);
        await _db.SaveChangesAsync();
        if (_audit != null)
            await _audit.LogAsync(userId, ret.BusinessProfileId, ret.BranchId, "ReturnReceived", "Return", ret.Id.ToString());
        if (tx != null) await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException) { if (tx != null) await tx.RollbackAsync(); throw new InvalidOperationException("Concurrency conflict"); }
    }

    public Task RefundAsync(Guid id, CreateRefundRequest r, Guid userId)
        => _db.Database.CreateExecutionStrategy().ExecuteAsync(() => RefundInternalAsync(id, r, userId));

    private async Task RefundInternalAsync(Guid id, CreateRefundRequest r, Guid userId)
    {
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        try { tx = await _db.Database.BeginTransactionAsync(); } catch (InvalidOperationException) { }
        try
        {
        var ret = await _db.Returns.Include(x => x.Sale).FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        if (ret.Status != ReturnStatus.Approved && ret.Status != ReturnStatus.Completed && ret.Status != ReturnStatus.PartiallyProcessed)
            throw new InvalidOperationException("Return not eligible for refund");
        if (r.Amount <= 0) throw new ArgumentException("Amount must be positive");
        if (ret.RefundedAmount + r.Amount > ret.RefundableAmount) throw new InvalidOperationException("Refund exceeds approved amount");
        // duplicate prevention by reference
        if (!string.IsNullOrWhiteSpace(r.Reference))
        {
            var dup = await _db.Payments.AnyAsync(p => p.Reference == r.Reference && p.Type == TransactionType.Refund);
            if (dup) throw new InvalidOperationException("Duplicate refund reference");
        }
        var payment = new Payment
        {
            PaymentNumber = "REF-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),
            CustomerId = ret.CustomerId,
            SaleId = ret.SaleId,
            Amount = r.Amount,
            Method = r.Method,
            Type = TransactionType.Refund,
            PaymentDate = DateTime.UtcNow,
            Notes = r.Notes,
            Reference = r.Reference,
            RecordedById = userId
        };
        _db.Payments.Add(payment);
        ret.RefundedAmount += r.Amount;
        ret.RefundAmount = ret.RefundedAmount;
        if (_outbox != null)
            await _outbox.EnqueueAsync("RefundRecorded", $"refund-recorded-{payment.Id}", userId, "Refund recorded", $"Refund {payment.PaymentNumber}", ret.BusinessProfileId, "Return", ret.Id);
        await _db.SaveChangesAsync();
        if (_audit != null)
            await _audit.LogAsync(userId, ret.BusinessProfileId, ret.BranchId, "RefundRecorded", "Return", ret.Id.ToString());
        if (tx != null) await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException) { if (tx != null) await tx.RollbackAsync(); throw new InvalidOperationException("Concurrency conflict"); }
    }

    public async Task CancelAsync(Guid id, Guid userId)
    {
        var ret = await _db.Returns.FindAsync(id) ?? throw new KeyNotFoundException();
        if (ret.Status == ReturnStatus.Completed) throw new InvalidOperationException("Cannot cancel completed return");
        ret.Status = ReturnStatus.Cancelled;
        ret.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<ReturnEligibilityDto> GetEligibilityAsync(Guid saleId)
    {
        var sale = await _db.Sales.Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == saleId) ?? throw new KeyNotFoundException();
        var prevReturns = await _db.Returns.Include(x => x.Items).Where(x => x.SaleId == sale.Id && x.Status != ReturnStatus.Cancelled && x.Status != ReturnStatus.Rejected).ToListAsync();
        var returnedBySaleItem = prevReturns.SelectMany(x => x.Items).GroupBy(i => i.SaleItemId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        var dto = new ReturnEligibilityDto { SaleId = sale.Id, InvoiceNumber = sale.InvoiceNumber };
        foreach (var si in sale.Items)
        {
            var already = returnedBySaleItem.TryGetValue(si.Id, out var ar) ? ar : 0;
            dto.Items.Add(new EligibleItemDto
            {
                SaleItemId = si.Id,
                ProductId = si.ProductId,
                ProductName = si.ProductName ?? si.Product?.Name,
                OriginalQuantity = si.Quantity,
                ReturnedQuantity = already,
                EligibleQuantity = si.Quantity - already,
                UnitPrice = si.UnitPrice
            });
        }
        return dto;
    }

    private static ReturnDto Map(Return r) => new()
    {
        Id = r.Id, ReturnNumber = r.ReturnNumber, SaleId = r.SaleId, InvoiceNumber = r.Sale?.InvoiceNumber,
        BusinessProfileId = r.BusinessProfileId, BranchId = r.BranchId, CustomerId = r.CustomerId,
        ReturnDate = r.ReturnDate, Subtotal = r.Subtotal, TaxAmount = r.TaxAmount, TotalAmount = r.TotalAmount,
        RefundableAmount = r.RefundableAmount, RefundedAmount = r.RefundedAmount, Reason = r.Reason, Status = r.Status,
        Items = r.Items.Select(i => new ReturnItemDto { Id = i.Id, ProductId = i.ProductId, ProductName = i.ProductName ?? i.Product?.Name, Quantity = i.Quantity, QuantityApproved = i.QuantityApproved, QuantityReceived = i.QuantityReceived, UnitPrice = i.UnitPrice, AppliedTaxRate = i.AppliedTaxRate, TaxAmount = i.TaxAmount, Total = i.Total, RefundAmount = i.RefundAmount, Condition = i.Condition, RestockDecision = i.RestockDecision }).ToList()
    };
}