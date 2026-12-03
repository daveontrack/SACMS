using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Inventory;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class InventoryService : IInventoryService
{
    private readonly IApplicationDbContext _db;
    public InventoryService(IApplicationDbContext db) { _db = db; }

    public async Task<PagedResult<InventoryTransactionDto>> GetTransactionsAsync(PagedQuery query, Guid? productId = null, Guid? businessId = null)
    {
        var q = _db.InventoryTransactions.Include(t => t.Product).ThenInclude(p => p.Branch).AsQueryable();
        if (productId.HasValue) q = q.Where(t => t.ProductId == productId);
        if (businessId.HasValue) q = q.Where(t => t.Product.Branch == null || t.Product.Branch.BusinessProfileId == businessId.Value);
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var items = await q.OrderByDescending(t => t.TransactionDate).Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<InventoryTransactionDto> { Items = items.Select(Map).ToList(), TotalCount = total, Page = page, PageSize = size };
    }

    public async Task AdjustAsync(StockAdjustmentRequest r, Guid userId, Guid? businessId = null)
    {
        var p = await _db.Products.FindAsync(r.ProductId) ?? throw new KeyNotFoundException("Product not found");
        if (businessId.HasValue && p.BusinessProfileId.HasValue && p.BusinessProfileId.Value != businessId.Value)
            throw new InvalidOperationException("Product does not belong to this business");
        p.StockQuantity += r.Quantity;
        if (p.StockQuantity < 0) throw new InvalidOperationException("Insufficient stock");
        _db.InventoryTransactions.Add(new InventoryTransaction
        {
            ProductId = p.Id, Type = InventoryTransactionType.Adjustment, Quantity = r.Quantity,
            BalanceAfter = p.StockQuantity, Notes = r.Notes, CreatedById = userId
        });
        p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task TransferAsync(StockTransferRequest r, Guid userId, Guid? businessId = null)
    {
        var p = await _db.Products.FindAsync(r.ProductId) ?? throw new KeyNotFoundException("Product not found");
        if (businessId.HasValue && p.BusinessProfileId.HasValue && p.BusinessProfileId.Value != businessId.Value)
            throw new InvalidOperationException("Product does not belong to this business");
        if (p.StockQuantity < r.Quantity) throw new InvalidOperationException("Insufficient stock");
        p.StockQuantity -= r.Quantity;
        _db.InventoryTransactions.Add(new InventoryTransaction { ProductId = p.Id, Type = InventoryTransactionType.Transfer, Quantity = -r.Quantity, BalanceAfter = p.StockQuantity, Notes = r.Notes, CreatedById = userId });
        await _db.SaveChangesAsync();
    }

    public async Task<List<InventoryTransactionDto>> GetProductHistoryAsync(Guid productId, Guid? businessId = null)
    {
        var q = _db.InventoryTransactions.Include(t => t.Product).ThenInclude(p => p.Branch).Where(t => t.ProductId == productId);
        if (businessId.HasValue) q = q.Where(t => t.Product.Branch == null || t.Product.Branch.BusinessProfileId == businessId.Value);
        var items = await q.OrderByDescending(t => t.TransactionDate).ToListAsync();
        return items.Select(Map).ToList();
    }

    private static InventoryTransactionDto Map(InventoryTransaction t) => new()
    {
        Id = t.Id, ProductId = t.ProductId, ProductName = t.Product?.Name, Type = t.Type,
        Quantity = t.Quantity, BalanceAfter = t.BalanceAfter, Reference = t.Reference,
        Notes = t.Notes, TransactionDate = t.TransactionDate
    };
}
