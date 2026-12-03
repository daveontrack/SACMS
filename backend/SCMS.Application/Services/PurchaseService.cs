using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Purchases;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class PurchaseService : IPurchaseService
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService? _audit;
    private readonly IOutboxService? _outbox;
    public PurchaseService(IApplicationDbContext db, IAuditService? audit = null, IOutboxService? outbox = null) { _db = db; _audit = audit; _outbox = outbox; }

    private static string GenNumber() => "PO-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");

    public async Task<PagedResult<PurchaseDto>> GetPagedAsync(PagedQuery query, Guid? supplierId = null)
    {
        var q = _db.Purchases.Include(p => p.Supplier).Include(p => p.Items).ThenInclude(i => i.Product).AsQueryable();
        if (supplierId.HasValue) q = q.Where(p => p.SupplierId == supplierId.Value);
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var items = await q.OrderByDescending(p => p.PurchaseDate).Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<PurchaseDto> { Items = items.Select(Map).ToList(), TotalCount = total, Page = page, PageSize = size };
    }

    public async Task<PurchaseDto?> GetByIdAsync(Guid id)
    {
        var p = await _db.Purchases.Include(x => x.Supplier).Include(x => x.Items).ThenInclude(i => i.Product).FirstOrDefaultAsync(x => x.Id == id);
        return p == null ? null : Map(p);
    }

    public async Task<PurchaseDto> CreateAsync(CreatePurchaseRequest r, Guid userId, Guid? businessId = null)
    {
        if (businessId.HasValue)
        {
            var sup = await _db.Suppliers.FindAsync(r.SupplierId);
            if (sup != null && sup.BusinessProfileId.HasValue && sup.BusinessProfileId.Value != businessId.Value)
                throw new InvalidOperationException("Supplier does not belong to this business");
            var productIds = r.Items.Select(i => i.ProductId).Distinct().ToList();
            var prods = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();
            foreach (var pr in prods)
            {
                if (pr.BusinessProfileId.HasValue && pr.BusinessProfileId.Value != businessId.Value)
                    throw new InvalidOperationException("Product does not belong to this business");
            }
        }
        var p = new Purchase
        {
            PurchaseNumber = GenNumber(),
            BusinessProfileId = businessId ?? r.BusinessProfileId,
            SupplierId = r.SupplierId,
            BranchId = r.BranchId,
            PurchaseDate = r.PurchaseDate ?? DateTime.UtcNow,
            ExpectedDeliveryDate = r.ExpectedDeliveryDate,
            Notes = r.Notes,
            Status = PurchaseStatus.Draft,
            CreatedById = userId,
            DiscountAmount = r.DiscountAmount
        };
        decimal subtotal = 0; decimal taxTotal = 0; decimal discountTotal = r.DiscountAmount;
        foreach (var it in r.Items)
        {
            var prod = await _db.Products.FindAsync(it.ProductId);
            var taxRate = prod?.TaxRate ?? 0;
            var lineSubtotal = it.UnitPrice * it.Quantity - it.Discount;
            var tax = Math.Round(lineSubtotal * taxRate / 100m, 2);
            var line = new PurchaseItem
            {
                ProductId = it.ProductId,
                ProductName = prod?.Name,
                ProductSku = prod?.Sku,
                Quantity = it.Quantity,
                UnitPrice = it.UnitPrice,
                Discount = it.Discount,
                AppliedTaxRate = taxRate,
                TaxableAmount = lineSubtotal,
                TaxAmount = tax,
                Total = lineSubtotal + tax
            };
            p.Items.Add(line);
            subtotal += lineSubtotal;
            taxTotal += tax;
        }
        p.Subtotal = subtotal;
        p.TaxAmount = taxTotal;
        p.TotalAmount = subtotal + taxTotal - discountTotal;
        _db.Purchases.Add(p);
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(p.Id))!;
    }

    public async Task<PurchaseDto> ReceiveAsync(ReceivePurchaseRequest r, Guid userId)
    {
        var p = await _db.Purchases.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == r.PurchaseId) ?? throw new KeyNotFoundException();
        if (p.Status == PurchaseStatus.Cancelled) throw new InvalidOperationException("Cancelled purchase");
        if (p.Status == PurchaseStatus.Draft || p.Status == PurchaseStatus.Pending) throw new InvalidOperationException("Purchase must be approved before receiving");
        foreach (var ri in r.Items)
        {
            var item = p.Items.FirstOrDefault(x => x.Id == ri.PurchaseItemId) ?? throw new KeyNotFoundException("Item not found");
            var remaining = item.Quantity - item.ReceivedQuantity;
            if (ri.Quantity <= 0) throw new InvalidOperationException("Invalid quantity");
            if (ri.Quantity > remaining) throw new InvalidOperationException("Over-receive");
            item.ReceivedQuantity += ri.Quantity;
            var prod = await _db.Products.FindAsync(item.ProductId) ?? throw new KeyNotFoundException();
            prod.StockQuantity += ri.Quantity;
            prod.UpdatedAt = DateTime.UtcNow;
            _db.InventoryTransactions.Add(new InventoryTransaction { ProductId = prod.Id, Type = InventoryTransactionType.Purchase, Quantity = ri.Quantity, BalanceAfter = prod.StockQuantity, Reference = p.PurchaseNumber, CreatedById = userId, BranchId = p.BranchId });
        }
        p.ReceivedDate = DateTime.UtcNow;
        var allReceived = p.Items.All(i => i.ReceivedQuantity >= i.Quantity);
        var anyReceived = p.Items.Any(i => i.ReceivedQuantity > 0);
        p.Status = allReceived ? PurchaseStatus.Received : (anyReceived ? PurchaseStatus.PartiallyReceived : p.Status);
        if (_outbox != null)
            await _outbox.EnqueueAsync("PurchaseReceived", $"purchase-received-{p.Id}-{p.ReceivedDate:yyyyMMddHHmmss}", userId, "Purchase received", $"Purchase {p.PurchaseNumber}", p.BusinessProfileId, "Purchase", p.Id);
        await _db.SaveChangesAsync();
        if (_audit != null)
            await _audit.LogAsync(userId, p.BusinessProfileId, p.BranchId, "PurchaseReceived", "Purchase", p.Id.ToString());
        return (await GetByIdAsync(p.Id))!;
    }

    public async Task ApproveAsync(Guid id, Guid userId)
    {
        var p = await _db.Purchases.FindAsync(id) ?? throw new KeyNotFoundException();
        if (p.Status != PurchaseStatus.Draft && p.Status != PurchaseStatus.Pending) throw new InvalidOperationException("Cannot approve in current status");
        p.Status = PurchaseStatus.Approved;
        p.ApprovedAt = DateTime.UtcNow;
        p.ApprovedById = userId;
        p.UpdatedAt = DateTime.UtcNow;
        if (_outbox != null)
            await _outbox.EnqueueAsync("PurchaseApproved", $"purchase-approved-{p.Id}", userId, "Purchase approved", $"Purchase {p.PurchaseNumber}", p.BusinessProfileId, "Purchase", p.Id);
        await _db.SaveChangesAsync();
        if (_audit != null)
            await _audit.LogAsync(userId, p.BusinessProfileId, p.BranchId, "PurchaseApproved", "Purchase", p.Id.ToString());
    }

    public async Task CancelAsync(Guid id, Guid? userId = null)
    {
        var p = await _db.Purchases.FindAsync(id) ?? throw new KeyNotFoundException();
        if (p.Status == PurchaseStatus.Received) throw new InvalidOperationException("Cannot cancel received purchase");
        p.Status = PurchaseStatus.Cancelled; p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        if (_audit != null && userId.HasValue)
            await _audit.LogAsync(userId, p.BusinessProfileId, p.BranchId, "PurchaseCancelled", "Purchase", p.Id.ToString());
    }

    private static PurchaseDto Map(Purchase p) => new()
    {
        Id = p.Id, PurchaseNumber = p.PurchaseNumber, BusinessProfileId = p.BusinessProfileId, SupplierId = p.SupplierId, SupplierName = p.Supplier?.SupplierName,
        BranchId = p.BranchId, Status = p.Status, PurchaseDate = p.PurchaseDate, ExpectedDeliveryDate = p.ExpectedDeliveryDate,
        Subtotal = p.Subtotal, DiscountAmount = p.DiscountAmount, TaxAmount = p.TaxAmount, TotalAmount = p.TotalAmount, PaidAmount = p.PaidAmount,
        Notes = p.Notes, Items = p.Items.Select(i => new PurchaseItemDto { Id = i.Id, ProductId = i.ProductId, ProductName = i.ProductName ?? i.Product?.Name, ProductSku = i.ProductSku ?? i.Product?.Sku, Quantity = i.Quantity, ReceivedQuantity = i.ReceivedQuantity, UnitPrice = i.UnitPrice, Discount = i.Discount, AppliedTaxRate = i.AppliedTaxRate, TaxableAmount = i.TaxableAmount, TaxAmount = i.TaxAmount, Total = i.Total }).ToList()
    };
}
