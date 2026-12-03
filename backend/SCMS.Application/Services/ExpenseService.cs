using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Expenses;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class ExpenseService : IExpenseService
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService? _audit;
    private readonly INotificationService? _notif;
    public ExpenseService(IApplicationDbContext db, IAuditService? audit = null, INotificationService? notif = null) { _db = db; _audit = audit; _notif = notif; }

    public async Task<PagedResult<ExpenseDto>> GetPagedAsync(PagedQuery query, Guid? businessId = null, ExpenseStatus? status = null, ExpenseCategory? category = null, Guid? branchId = null)
    {
        var q = _db.Expenses.AsQueryable();
        if (businessId.HasValue) q = q.Where(e => e.BusinessProfileId == businessId.Value || (e.BranchId.HasValue && _db.Branches.Any(b => b.Id == e.BranchId.Value && b.BusinessProfileId == businessId.Value)));
        if (status.HasValue) q = q.Where(e => e.Status == status.Value);
        if (category.HasValue) q = q.Where(e => e.Category == category.Value);
        if (branchId.HasValue) q = q.Where(e => e.BranchId == branchId.Value);
        if (!string.IsNullOrWhiteSpace(query.Search)) q = q.Where(e => (e.Title ?? "").Contains(query.Search) || (e.ExpenseNumber).Contains(query.Search));
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var items = await q.OrderByDescending(e => e.ExpenseDate).Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<ExpenseDto> { Items = items.Select(Map).ToList(), TotalCount = total, Page = page, PageSize = size };
    }

    public async Task<ExpenseDto?> GetByIdAsync(Guid id)
    {
        var e = await _db.Expenses.FindAsync(id);
        return e == null ? null : Map(e);
    }

    public async Task<ExpenseDto> CreateAsync(CreateExpenseRequest r, Guid userId, Guid? businessId = null)
    {
        if (r.Amount <= 0) throw new ArgumentException("Amount must be positive");
        var e = new Expense
        {
            ExpenseNumber = "EXP-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),
            BusinessProfileId = businessId,
            Title = r.Title,
            Category = r.Category,
            CategoryId = r.CategoryId,
            Description = r.Description,
            Amount = r.Amount,
            ExpenseDate = r.ExpenseDate ?? DateTime.UtcNow,
            BranchId = r.BranchId,
            PaymentMethod = r.PaymentMethod,
            PaymentReference = r.PaymentReference,
            Payee = r.Payee,
            ReceiptUrl = r.ReceiptUrl,
            Notes = r.Notes,
            RecordedById = userId,
            Status = ExpenseStatus.Draft
        };
        _db.Expenses.Add(e);
        await _db.SaveChangesAsync();
        return Map(e);
    }

    public async Task<ExpenseDto> UpdateAsync(Guid id, UpdateExpenseRequest r)
    {
        var e = await _db.Expenses.FindAsync(id) ?? throw new KeyNotFoundException();
        if (e.Status != ExpenseStatus.Draft && e.Status != ExpenseStatus.Pending) throw new InvalidOperationException("Cannot edit in current status");
        e.Title = r.Title; e.Category = r.Category; e.CategoryId = r.CategoryId; e.Description = r.Description; e.Amount = r.Amount; e.ExpenseDate = r.ExpenseDate ?? e.ExpenseDate; e.BranchId = r.BranchId; e.PaymentMethod = r.PaymentMethod; e.PaymentReference = r.PaymentReference; e.Payee = r.Payee; e.ReceiptUrl = r.ReceiptUrl; e.Notes = r.Notes; e.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Map(e);
    }

    public async Task SubmitAsync(Guid id, Guid userId)
    {
        var e = await _db.Expenses.FindAsync(id) ?? throw new KeyNotFoundException();
        if (e.Status != ExpenseStatus.Draft) throw new InvalidOperationException("Only draft can be submitted");
        e.Status = ExpenseStatus.Pending;
        e.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task ApproveAsync(Guid id, Guid userId)
    {
        var e = await _db.Expenses.FindAsync(id) ?? throw new KeyNotFoundException();
        if (e.Status != ExpenseStatus.Pending) throw new InvalidOperationException("Not pending");
        if (e.RecordedById == userId) throw new InvalidOperationException("Cannot approve own expense");
        e.Status = ExpenseStatus.Approved;
        e.ApprovedById = userId;
        e.ApprovedAt = DateTime.UtcNow;
        e.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        if (_audit != null) try { await _audit.LogAsync(userId, e.BusinessProfileId, e.BranchId, "ExpenseApproved", "Expense", e.Id.ToString()); } catch { }
        if (_notif != null) try { await _notif.CreateAsync(e.RecordedById, "Expense approved", e.Title, "Expense", e.BusinessProfileId, "Expense", e.Id); } catch { }
    }

    public async Task RejectAsync(Guid id, Guid userId, string? reason = null)
    {
        var e = await _db.Expenses.FindAsync(id) ?? throw new KeyNotFoundException();
        if (e.Status != ExpenseStatus.Pending) throw new InvalidOperationException("Not pending");
        e.Status = ExpenseStatus.Rejected;
        e.RejectionReason = reason;
        e.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task PayAsync(Guid id, PayExpenseRequest r, Guid userId)
    {
        var e = await _db.Expenses.FindAsync(id) ?? throw new KeyNotFoundException();
        if (e.Status != ExpenseStatus.Approved && e.Status != ExpenseStatus.Pending) throw new InvalidOperationException("Not payable");
        if (r.Amount <= 0) throw new ArgumentException("Amount must be positive");
        var outstanding = e.Amount - e.PaidAmount;
        if (r.Amount > outstanding) throw new InvalidOperationException("Overpayment");
        // duplicate prevention by reference
        if (!string.IsNullOrWhiteSpace(r.Reference))
        {
            var dup = await _db.Payments.AnyAsync(p => p.Reference == r.Reference && p.ExpenseId == e.Id);
            if (dup) throw new InvalidOperationException("Duplicate payment");
        }
        var payment = new Payment
        {
            PaymentNumber = "EXP-PAY-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),
            ExpenseId = e.Id,
            Amount = r.Amount,
            Method = r.Method,
            Type = TransactionType.Expense,
            PaymentDate = DateTime.UtcNow,
            Notes = r.Notes,
            Reference = r.Reference,
            RecordedById = userId
        };
        _db.Payments.Add(payment);
        e.PaidAmount += r.Amount;
        if (e.PaidAmount >= e.Amount) e.Status = ExpenseStatus.Paid;
        e.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        if (_audit != null) try { await _audit.LogAsync(userId, e.BusinessProfileId, e.BranchId, "ExpensePaid", "Expense", e.Id.ToString()); } catch { }
        if (_notif != null) try { await _notif.CreateAsync(e.RecordedById, "Expense paid", e.Title, "Expense", e.BusinessProfileId, "Expense", e.Id); } catch { }
    }

    public async Task SetReceiptUrlAsync(Guid id, string url)
    {
        var e = await _db.Expenses.FindAsync(id) ?? throw new KeyNotFoundException();
        e.ReceiptUrl = url;
        e.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task CancelAsync(Guid id, Guid userId)
    {
        var e = await _db.Expenses.FindAsync(id) ?? throw new KeyNotFoundException();
        if (e.Status == ExpenseStatus.Paid) throw new InvalidOperationException("Cannot cancel paid expense");
        e.Status = ExpenseStatus.Cancelled;
        e.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var e = await _db.Expenses.FindAsync(id) ?? throw new KeyNotFoundException();
        e.IsDeleted = true;
        e.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<List<ExpenseCategoryDto>> GetCategoriesAsync(Guid? businessId = null)
    {
        var q = _db.ExpenseCategories.AsQueryable();
        if (businessId.HasValue) q = q.Where(c => c.BusinessProfileId == businessId.Value || c.BusinessProfileId == null);
        var list = await q.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        return list.Select(c => new ExpenseCategoryDto { Id = c.Id, Name = c.Name, Description = c.Description, BusinessProfileId = c.BusinessProfileId, IsActive = c.IsActive }).ToList();
    }

    public async Task<ExpenseCategoryDto> CreateCategoryAsync(CreateExpenseCategoryRequest r, Guid? businessId = null)
    {
        var c = new ExpenseCategoryEntity { Name = r.Name, Description = r.Description, BusinessProfileId = businessId, IsActive = true };
        _db.ExpenseCategories.Add(c);
        await _db.SaveChangesAsync();
        return new ExpenseCategoryDto { Id = c.Id, Name = c.Name, Description = c.Description, BusinessProfileId = c.BusinessProfileId, IsActive = c.IsActive };
    }

    public async Task UpdateCategoryAsync(Guid id, UpdateExpenseCategoryRequest r)
    {
        var c = await _db.ExpenseCategories.FindAsync(id) ?? throw new KeyNotFoundException();
        c.Name = r.Name; c.Description = r.Description; c.IsActive = r.IsActive; c.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteCategoryAsync(Guid id)
    {
        var used = await _db.Expenses.AnyAsync(e => e.CategoryId == id);
        if (used) throw new InvalidOperationException("Category in use");
        var c = await _db.ExpenseCategories.FindAsync(id) ?? throw new KeyNotFoundException();
        c.IsDeleted = true; c.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<object> GetStatisticsAsync(Guid? businessId, DateTime? from, DateTime? to, Guid? branchId)
    {
        var q = _db.Expenses.AsQueryable();
        if (businessId.HasValue) q = q.Where(e => e.BusinessProfileId == businessId.Value || (e.BranchId.HasValue && _db.Branches.Any(b => b.Id == e.BranchId.Value && b.BusinessProfileId == businessId.Value)));
        if (branchId.HasValue) q = q.Where(e => e.BranchId == branchId.Value);
        if (from.HasValue) q = q.Where(e => e.ExpenseDate >= from.Value);
        if (to.HasValue) q = q.Where(e => e.ExpenseDate <= to.Value);
        var list = await q.ToListAsync();
        var today = DateTime.UtcNow.Date;
        return new
        {
            TodayTotal = list.Where(e => e.ExpenseDate.Date == today).Sum(e => e.Amount),
            TotalExpenses = list.Sum(e => e.Amount),
            PaidTotal = list.Where(e => e.Status == ExpenseStatus.Paid).Sum(e => e.Amount),
            PendingCount = list.Count(e => e.Status == ExpenseStatus.Pending),
            UnpaidTotal = list.Where(e => e.Status != ExpenseStatus.Paid && e.Status != ExpenseStatus.Cancelled && e.Status != ExpenseStatus.Rejected).Sum(e => e.Amount - e.PaidAmount),
            ByCategory = list.GroupBy(e => e.Category).Select(g => new { Category = g.Key, Total = g.Sum(e => e.Amount) }).ToList(),
            ByBranch = list.GroupBy(e => e.BranchId).Select(g => new { BranchId = g.Key, Total = g.Sum(e => e.Amount) }).ToList()
        };
    }

    private static ExpenseDto Map(Expense e) => new()
    {
        Id = e.Id, ExpenseNumber = e.ExpenseNumber, BusinessProfileId = e.BusinessProfileId, Title = e.Title, Category = e.Category, CategoryId = e.CategoryId, Description = e.Description, Amount = e.Amount, PaidAmount = e.PaidAmount, ExpenseDate = e.ExpenseDate, Status = e.Status, PaymentMethod = e.PaymentMethod, PaymentReference = e.PaymentReference, Payee = e.Payee, BranchId = e.BranchId, ReceiptUrl = e.ReceiptUrl, Notes = e.Notes, RecordedById = e.RecordedById, ApprovedById = e.ApprovedById, ApprovedAt = e.ApprovedAt, RejectionReason = e.RejectionReason
    };
}