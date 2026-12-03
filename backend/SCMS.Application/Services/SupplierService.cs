using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Suppliers;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class SupplierService : ISupplierService
{
    private readonly IApplicationDbContext _db;
    public SupplierService(IApplicationDbContext db) { _db = db; }

    private IQueryable<Supplier> BaseQuery(List<Guid>? allowedBranchIds)
    {
        var q = _db.Suppliers.Where(s => !s.IsDeleted);
        if (allowedBranchIds != null)
            q = q.Where(s => s.BranchId == null || allowedBranchIds.Contains(s.BranchId.Value));
        return q;
    }

    public async Task<PagedResult<SupplierDto>> GetPagedAsync(PagedQuery query, string? type, string? region, bool? active, bool? hasBalance, List<Guid>? allowedBranchIds = null, Guid? businessId = null)
    {
        var q = BaseQuery(allowedBranchIds);
        if (businessId.HasValue) q = q.Where(s => s.BusinessProfileId == businessId.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.ToLower();
            q = q.Where(x => x.SupplierName.ToLower().Contains(s) || x.Phone.Contains(s) || (x.SupplierCode != null && x.SupplierCode.ToLower().Contains(s)));
        }
        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<SupplierType>(type, true, out var st)) q = q.Where(x => x.SupplierType == st);
        if (!string.IsNullOrWhiteSpace(region)) q = q.Where(x => x.Region == region);
        if (active.HasValue) q = q.Where(x => x.IsActive == active.Value);
        if (hasBalance == true) q = q.Where(x => x.OutstandingBalance > 0);
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var items = await q.OrderBy(x => x.SupplierName).Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<SupplierDto> { Items = items.Select(Map).ToList(), TotalCount = total, Page = page, PageSize = size };
    }

    public async Task<SupplierDto?> GetByIdAsync(Guid id)
    {
        var s = await _db.Suppliers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        return s == null ? null : Map(s);
    }

    public async Task<SupplierDto> CreateAsync(CreateSupplierRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.SupplierName)) throw new ArgumentException("SupplierName required");
        if (string.IsNullOrWhiteSpace(r.Phone)) throw new ArgumentException("Phone required");
        if (!IsValidPhone(r.Phone)) throw new ArgumentException("Invalid phone number");
        if (!string.IsNullOrWhiteSpace(r.AlternativePhone) && !IsValidPhone(r.AlternativePhone)) throw new ArgumentException("Invalid alternative phone");
        if (r.CreditLimit < 0) throw new ArgumentException("CreditLimit cannot be negative");
        if (!string.IsNullOrWhiteSpace(r.Tin) && !IsValidTin(r.Tin)) throw new ArgumentException("Invalid TIN");
        if (!string.IsNullOrWhiteSpace(r.SupplierCode))
        {
            var dup = await _db.Suppliers.AnyAsync(s => s.SupplierCode == r.SupplierCode && s.BusinessProfileId == r.BusinessProfileId && !s.IsDeleted);
            if (dup) throw new InvalidOperationException("Supplier code already exists");
        }
        r.Phone = NormalizePhone(r.Phone);
        if (!string.IsNullOrWhiteSpace(r.AlternativePhone)) r.AlternativePhone = NormalizePhone(r.AlternativePhone);
        var s = new Supplier
        {
            BusinessProfileId = r.BusinessProfileId,
            SupplierCode = r.SupplierCode,
            SupplierType = r.SupplierType,
            SupplierName = r.SupplierName,
            ContactPerson = r.ContactPerson,
            BusinessName = r.BusinessName,
            Phone = r.Phone,
            AlternativePhone = r.AlternativePhone,
            Email = r.Email,
            Tin = r.Tin,
            Region = r.Region,
            Zone = r.Zone,
            Woreda = r.Woreda,
            Kebele = r.Kebele,
            StreetAddress = r.StreetAddress,
            Address = r.Address,
            PaymentTerms = r.PaymentTerms,
            Notes = r.Notes,
            CreditLimit = r.CreditLimit,
            IsActive = true
        };
        _db.Suppliers.Add(s); await _db.SaveChangesAsync(); return Map(s);
    }

    public async Task<SupplierDto> UpdateAsync(Guid id, UpdateSupplierRequest r)
    {
        var s = await _db.Suppliers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted) ?? throw new KeyNotFoundException("Supplier not found");
        if (string.IsNullOrWhiteSpace(r.SupplierName)) throw new ArgumentException("SupplierName required");
        if (string.IsNullOrWhiteSpace(r.Phone)) throw new ArgumentException("Phone required");
        if (!IsValidPhone(r.Phone)) throw new ArgumentException("Invalid phone number");
        if (!string.IsNullOrWhiteSpace(r.AlternativePhone) && !IsValidPhone(r.AlternativePhone)) throw new ArgumentException("Invalid alternative phone");
        if (r.CreditLimit < 0) throw new ArgumentException("CreditLimit cannot be negative");
        if (!string.IsNullOrWhiteSpace(r.Tin) && !IsValidTin(r.Tin)) throw new ArgumentException("Invalid TIN");
        if (!string.IsNullOrWhiteSpace(r.SupplierCode) && r.SupplierCode != s.SupplierCode)
        {
            var dup = await _db.Suppliers.AnyAsync(x => x.Id != id && x.SupplierCode == r.SupplierCode && x.BusinessProfileId == s.BusinessProfileId && !x.IsDeleted);
            if (dup) throw new InvalidOperationException("Supplier code already exists");
        }
        r.Phone = NormalizePhone(r.Phone);
        if (!string.IsNullOrWhiteSpace(r.AlternativePhone)) r.AlternativePhone = NormalizePhone(r.AlternativePhone);
        s.BusinessProfileId = r.BusinessProfileId ?? s.BusinessProfileId;
        s.SupplierCode = r.SupplierCode ?? s.SupplierCode;
        s.SupplierType = r.SupplierType;
        s.SupplierName = r.SupplierName;
        s.ContactPerson = r.ContactPerson;
        s.BusinessName = r.BusinessName;
        s.Phone = r.Phone;
        s.AlternativePhone = r.AlternativePhone;
        s.Email = r.Email;
        s.Tin = r.Tin;
        s.Region = r.Region;
        s.Zone = r.Zone;
        s.Woreda = r.Woreda;
        s.Kebele = r.Kebele;
        s.StreetAddress = r.StreetAddress;
        s.Address = r.Address;
        s.PaymentTerms = r.PaymentTerms;
        s.Notes = r.Notes;
        s.CreditLimit = r.CreditLimit;
        // OutstandingBalance not modified
        s.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(); return Map(s);
    }

    public async Task DeleteAsync(Guid id)
    {
        var s = await _db.Suppliers.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException("Supplier not found");
        var hasHistory = await _db.Purchases.AnyAsync(p => p.SupplierId == id) || await _db.Payments.AnyAsync(p => p.SupplierId == id);
        if (hasHistory) throw new InvalidOperationException("Supplier has financial history; deactivate instead");
        s.IsDeleted = true; s.UpdatedAt = DateTime.UtcNow; await _db.SaveChangesAsync();
    }

    public async Task SetStatusAsync(Guid id, bool isActive)
    {
        var s = await _db.Suppliers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted) ?? throw new KeyNotFoundException("Supplier not found");
        s.IsActive = isActive;
        s.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<List<SupplierDto>> SearchAsync(string term)
    {
        var s = term.ToLower();
        var items = await _db.Suppliers.Where(x => !x.IsDeleted && x.SupplierName.ToLower().Contains(s)).Take(20).ToListAsync();
        return items.Select(Map).ToList();
    }

    public async Task<SupplierStatsDto> GetStatisticsAsync(List<Guid>? allowedBranchIds = null, Guid? businessId = null)
    {
        var q = BaseQuery(allowedBranchIds);
        if (businessId.HasValue) q = q.Where(s => s.BusinessProfileId == businessId.Value);
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return new SupplierStatsDto
        {
            Total = await q.CountAsync(),
            Active = await q.CountAsync(s => s.IsActive),
            Inactive = await q.CountAsync(s => !s.IsActive),
            NewThisMonth = await q.CountAsync(s => s.CreatedAt >= monthStart),
            WithOutstanding = await q.CountAsync(s => s.OutstandingBalance > 0),
            TotalOutstanding = await q.SumAsync(s => (decimal?)s.OutstandingBalance) ?? 0
        };
    }

    public async Task<SupplierBalanceDto> GetBalanceAsync(Guid id)
    {
        var s = await _db.Suppliers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted) ?? throw new KeyNotFoundException("Supplier not found");
        return new SupplierBalanceDto { SupplierId = s.Id, CreditLimit = s.CreditLimit, OutstandingBalance = s.OutstandingBalance, AvailableCredit = s.CreditLimit - s.OutstandingBalance };
    }

    public async Task<SupplierTransactionsDto> GetTransactionsAsync(Guid id)
    {
        var items = new List<SupplierTransactionDto>();
        var purchases = await _db.Purchases.Where(p => p.SupplierId == id).OrderByDescending(p => p.PurchaseDate).ToListAsync();
        foreach (var p in purchases)
            items.Add(new SupplierTransactionDto { Type = "Purchase", Reference = p.PurchaseNumber, Date = p.PurchaseDate, Amount = p.TotalAmount, Status = p.Status.ToString() });
        var payments = await _db.Payments.Where(p => p.SupplierId == id).OrderByDescending(p => p.PaymentDate).ToListAsync();
        foreach (var p in payments)
            items.Add(new SupplierTransactionDto { Type = "Payment", Reference = p.PaymentNumber, Date = p.PaymentDate, Amount = p.Amount, Status = p.Status.ToString() });
        items = items.OrderByDescending(i => i.Date).ToList();
        return new SupplierTransactionsDto { SupplierId = id, Items = items };
    }

    public async Task<List<SupplierTransactionDto>> GetPurchasesAsync(Guid id)
    {
        var purchases = await _db.Purchases.Where(p => p.SupplierId == id).OrderByDescending(p => p.PurchaseDate).ToListAsync();
        return purchases.Select(p => new SupplierTransactionDto { Type = "Purchase", Reference = p.PurchaseNumber, Date = p.PurchaseDate, Amount = p.TotalAmount, Status = p.Status.ToString() }).ToList();
    }

    public async Task<List<SupplierTransactionDto>> GetPaymentsAsync(Guid id)
    {
        var payments = await _db.Payments.Where(p => p.SupplierId == id).OrderByDescending(p => p.PaymentDate).ToListAsync();
        return payments.Select(p => new SupplierTransactionDto { Type = "Payment", Reference = p.PaymentNumber, Date = p.PaymentDate, Amount = p.Amount, Status = p.Status.ToString() }).ToList();
    }

    private static bool IsValidPhone(string phone)
    {
        var p = phone.Trim();
        if (p.StartsWith("+251")) return p.Length == 13 && p.Substring(4).All(char.IsDigit);
        if (p.StartsWith("0")) return (p.StartsWith("09") || p.StartsWith("07")) && p.Length == 10 && p.All(char.IsDigit);
        return false;
    }
    private static string NormalizePhone(string phone)
    {
        var p = phone.Trim();
        if (p.StartsWith("+251")) return p;
        if (p.StartsWith("0")) return "+251" + p.Substring(1);
        return p;
    }
    private static bool IsValidTin(string tin)
    {
        var t = tin.Trim();
        return t.Length == 10 && t.All(char.IsDigit);
    }

    private static SupplierDto Map(Supplier s) => new()
    {
        Id = s.Id, BusinessProfileId = s.BusinessProfileId, SupplierCode = s.SupplierCode, SupplierType = s.SupplierType,
        SupplierName = s.SupplierName, ContactPerson = s.ContactPerson, BusinessName = s.BusinessName,
        Phone = s.Phone, AlternativePhone = s.AlternativePhone, Email = s.Email, Tin = s.Tin,
        Region = s.Region, Zone = s.Zone, Woreda = s.Woreda, Kebele = s.Kebele, StreetAddress = s.StreetAddress, Address = s.Address,
        PaymentTerms = s.PaymentTerms, Notes = s.Notes, CreditLimit = s.CreditLimit, OutstandingBalance = s.OutstandingBalance,
        AvailableCredit = s.CreditLimit - s.OutstandingBalance, IsActive = s.IsActive
    };
}
