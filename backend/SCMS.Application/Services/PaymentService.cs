using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Payments;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService? _audit;
    public PaymentService(IApplicationDbContext db, IAuditService? audit = null) { _db = db; _audit = audit; }

    public async Task<PagedResult<PaymentDto>> GetPagedAsync(PagedQuery query)
    {
        var q = _db.Payments.Include(p => p.Customer).Include(p => p.Supplier).Include(p => p.Allocations).AsQueryable();
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var items = await q.OrderByDescending(p => p.PaymentDate).Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<PaymentDto> { Items = items.Select(Map).ToList(), TotalCount = total, Page = page, PageSize = size };
    }

    public async Task<PaymentDto> CreateAsync(CreatePaymentRequest r, Guid userId)
    {
        if (r.Amount <= 0) throw new ArgumentException("Amount must be positive");
        // duplicate prevention by reference
        if (!string.IsNullOrWhiteSpace(r.Reference))
        {
            var dup = await _db.Payments.AnyAsync(p => p.Reference == r.Reference && p.SupplierId == r.SupplierId && p.CustomerId == r.CustomerId);
            if (dup) throw new InvalidOperationException("Duplicate payment reference");
        }
        // validate against outstanding balance
        if (r.SupplierId.HasValue)
        {
            var sup = await _db.Suppliers.FindAsync(r.SupplierId.Value);
            if (sup != null && r.Amount > sup.OutstandingBalance && sup.OutstandingBalance > 0) throw new InvalidOperationException("Amount exceeds outstanding balance");
        }
        if (r.CustomerId.HasValue)
        {
            var cust = await _db.Customers.FindAsync(r.CustomerId.Value);
            if (cust != null && r.Amount > cust.OutstandingBalance && cust.OutstandingBalance > 0) throw new InvalidOperationException("Amount exceeds outstanding balance");
        }
        var p = new Payment
        {
            PaymentNumber = "PAY-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),
            CustomerId = r.CustomerId, SupplierId = r.SupplierId, SaleId = r.SaleId, PurchaseId = r.PurchaseId,
            Amount = r.Amount, Method = r.Method, Type = r.Type, PaymentDate = r.PaymentDate ?? DateTime.UtcNow,
            Notes = r.Notes, Reference = r.Reference, RecordedById = userId
        };
        _db.Payments.Add(p);

        // Update balances
        if (r.CustomerId.HasValue)
        {
            var cust = await _db.Customers.FindAsync(r.CustomerId.Value);
            if (cust != null) { cust.OutstandingBalance -= r.Amount; if (cust.OutstandingBalance < 0) cust.OutstandingBalance = 0; cust.UpdatedAt = DateTime.UtcNow; }
        }
        if (r.SupplierId.HasValue)
        {
            var sup = await _db.Suppliers.FindAsync(r.SupplierId.Value);
            if (sup != null) { sup.OutstandingBalance -= r.Amount; if (sup.OutstandingBalance < 0) sup.OutstandingBalance = 0; sup.UpdatedAt = DateTime.UtcNow; }
        }
        // If linked to sale, update paid amount
        if (r.SaleId.HasValue)
        {
            var sale = await _db.Sales.FindAsync(r.SaleId.Value);
            if (sale != null && sale.Status == SaleStatus.Cancelled) throw new InvalidOperationException("Cannot pay cancelled sale");
            if (sale != null)
            {
                sale.PaidAmount += r.Amount;
                sale.PaymentStatus = sale.PaidAmount >= sale.TotalAmount ? PaymentStatus.Paid : PaymentStatus.PartiallyPaid;
                sale.UpdatedAt = DateTime.UtcNow;
            }
        }
        if (r.PurchaseId.HasValue)
        {
            var pur = await _db.Purchases.FindAsync(r.PurchaseId.Value);
            if (pur != null) { pur.PaidAmount += r.Amount; pur.UpdatedAt = DateTime.UtcNow;             }
        }

        // Allocations
        if (r.Allocations != null && r.Allocations.Count > 0)
        {
            decimal totalAlloc = 0;
            foreach (var alloc in r.Allocations)
            {
                if (alloc.Amount <= 0) throw new ArgumentException("Allocation amount must be positive");
                var pur = await _db.Purchases.FirstOrDefaultAsync(p => p.Id == alloc.PurchaseId) ?? throw new KeyNotFoundException("Purchase not found");
                if (r.SupplierId.HasValue && pur.SupplierId != r.SupplierId.Value) throw new InvalidOperationException("Purchase does not belong to supplier");
                var outstanding = pur.TotalAmount - pur.PaidAmount;
                if (alloc.Amount > outstanding) throw new InvalidOperationException("Allocation exceeds purchase outstanding");
                totalAlloc += alloc.Amount;
                if (totalAlloc > r.Amount) throw new InvalidOperationException("Total allocations exceed payment amount");
                // after loop check equality

                var dupAlloc = await _db.PaymentAllocations.AnyAsync(a => a.PaymentId == p.Id && a.PurchaseId == alloc.PurchaseId);
                if (dupAlloc) throw new InvalidOperationException("Duplicate allocation");
                var allocEntity = new PaymentAllocation { PaymentId = p.Id, PurchaseId = alloc.PurchaseId, Amount = alloc.Amount };
                _db.PaymentAllocations.Add(allocEntity);
                p.Allocations.Add(allocEntity);
                pur.PaidAmount += alloc.Amount;
                pur.UpdatedAt = DateTime.UtcNow;
            }
            if (totalAlloc != r.Amount) throw new InvalidOperationException("Payment amount must equal total allocation amount");
        }

        await _db.SaveChangesAsync();
        if (_audit != null)
        {
            var action = p.Type == TransactionType.SupplierPayment ? "SupplierPaymentRecorded" : "CustomerPaymentReceived";
            await _audit.LogAsync(userId, null, p.BranchId, action, "Payment", p.Id.ToString());
        }
        return Map(p);
    }

    public async Task<List<PaymentDto>> GetByCustomerAsync(Guid customerId)
    {
        var items = await _db.Payments.Include(p => p.Customer).Include(p => p.Allocations).Where(p => p.CustomerId == customerId).OrderByDescending(p => p.PaymentDate).ToListAsync();
        return items.Select(Map).ToList();
    }

    public async Task<List<PaymentDto>> GetBySupplierAsync(Guid supplierId)
    {
        var items = await _db.Payments.Include(p => p.Supplier).Include(p => p.Allocations).Where(p => p.SupplierId == supplierId).OrderByDescending(p => p.PaymentDate).ToListAsync();
        return items.Select(Map).ToList();
    }

    private static PaymentDto Map(Payment p) => new()
    {
        Id = p.Id, PaymentNumber = p.PaymentNumber, Reference = p.Reference, CustomerId = p.CustomerId,
        CustomerName = p.Customer?.FullName, SupplierId = p.SupplierId, SupplierName = p.Supplier?.SupplierName,
        SaleId = p.SaleId, PurchaseId = p.PurchaseId, Amount = p.Amount, Method = p.Method, Type = p.Type,
        PaymentDate = p.PaymentDate, Status = p.Status, Notes = p.Notes,
        Allocations = p.Allocations.Select(a => new PaymentAllocationDto { PurchaseId = a.PurchaseId, Amount = a.Amount }).ToList()
    };
}
