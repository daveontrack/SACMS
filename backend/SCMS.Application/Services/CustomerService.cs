using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Customers;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly IApplicationDbContext _db;
    public CustomerService(IApplicationDbContext db) { _db = db; }

    private IQueryable<Customer> BaseQuery(List<Guid>? allowedBranchIds)
    {
        var q = _db.Customers.Where(c => !c.IsDeleted);
        if (allowedBranchIds != null)
            q = q.Where(c => c.BranchId == null || allowedBranchIds.Contains(c.BranchId.Value));
        return q;
    }

    public async Task<PagedResult<CustomerDto>> GetPagedAsync(PagedQuery query, string? type, string? region, bool? active, bool? hasBalance, List<Guid>? allowedBranchIds = null, Guid? businessId = null)
    {
        var q = BaseQuery(allowedBranchIds);
        if (businessId.HasValue) q = q.Where(c => c.BusinessProfileId == businessId.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.ToLower();
            q = q.Where(c => c.FullName.ToLower().Contains(s) || (c.Phone != null && c.Phone.Contains(s)) || (c.BusinessName != null && c.BusinessName.ToLower().Contains(s)) || (c.CustomerCode != null && c.CustomerCode.ToLower().Contains(s)));
        }
        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<CustomerType>(type, true, out var ct)) q = q.Where(c => c.CustomerType == ct);
        if (!string.IsNullOrWhiteSpace(region)) q = q.Where(c => c.Region == region);
        if (active.HasValue) q = q.Where(c => c.IsActive == active.Value);
        if (hasBalance == true) q = q.Where(c => c.OutstandingBalance > 0);
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var sort = query.SortBy?.ToLower();
        IOrderedQueryable<Customer> ordered = sort switch
        {
            "name" => q.OrderBy(c => c.FullName),
            "balance" => q.OrderByDescending(c => c.OutstandingBalance),
            _ => q.OrderBy(c => c.FullName)
        };
        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<CustomerDto> { Items = items.Select(Map).ToList(), TotalCount = total, Page = page, PageSize = size };
    }

    public async Task<CustomerDto?> GetByIdAsync(Guid id)
    {
        var c = await _db.Customers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        return c == null ? null : Map(c);
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.FullName)) throw new ArgumentException("FullName required");
        if (string.IsNullOrWhiteSpace(r.Phone)) throw new ArgumentException("Phone required");
        if (!IsValidPhone(r.Phone)) throw new ArgumentException("Invalid phone number");
        if (!string.IsNullOrWhiteSpace(r.AlternativePhone) && !IsValidPhone(r.AlternativePhone)) throw new ArgumentException("Invalid alternative phone");
        if (r.CreditLimit < 0) throw new ArgumentException("CreditLimit cannot be negative");
        if (!string.IsNullOrWhiteSpace(r.Tin) && !IsValidTin(r.Tin)) throw new ArgumentException("Invalid TIN");
        r.Phone = NormalizePhone(r.Phone);
        if (!string.IsNullOrWhiteSpace(r.AlternativePhone)) r.AlternativePhone = NormalizePhone(r.AlternativePhone);
        // duplicate code
        if (!string.IsNullOrWhiteSpace(r.CustomerCode))
        {
            var dup = await _db.Customers.AnyAsync(c => c.CustomerCode == r.CustomerCode && c.BusinessProfileId == r.BusinessProfileId && !c.IsDeleted);
            if (dup) throw new InvalidOperationException("Customer code already exists");
        }
        var c = new Customer
        {
            BusinessProfileId = r.BusinessProfileId,
            CustomerCode = r.CustomerCode,
            FullName = r.FullName, BusinessName = r.BusinessName, CustomerType = r.CustomerType,
            Phone = r.Phone, AlternativePhone = r.AlternativePhone, Email = r.Email, Tin = r.Tin,
            Region = r.Region, Zone = r.Zone, Woreda = r.Woreda, Kebele = r.Kebele, City = r.City,
            SubCity = r.SubCity, StreetAddress = r.StreetAddress, Address = r.Address, CreditLimit = r.CreditLimit,
            IsActive = true, Status = CustomerStatus.Active
        };
        _db.Customers.Add(c);
        await _db.SaveChangesAsync();
        return Map(c);
    }

    public async Task<CustomerDto> UpdateAsync(Guid id, UpdateCustomerRequest r)
    {
        var c = await _db.Customers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted) ?? throw new KeyNotFoundException("Customer not found");
        if (string.IsNullOrWhiteSpace(r.FullName)) throw new ArgumentException("FullName required");
        if (string.IsNullOrWhiteSpace(r.Phone)) throw new ArgumentException("Phone required");
        if (!IsValidPhone(r.Phone)) throw new ArgumentException("Invalid phone number");
        if (!string.IsNullOrWhiteSpace(r.AlternativePhone) && !IsValidPhone(r.AlternativePhone)) throw new ArgumentException("Invalid alternative phone");
        if (r.CreditLimit < 0) throw new ArgumentException("CreditLimit cannot be negative");
        if (!string.IsNullOrWhiteSpace(r.Tin) && !IsValidTin(r.Tin)) throw new ArgumentException("Invalid TIN");
        r.Phone = NormalizePhone(r.Phone);
        if (!string.IsNullOrWhiteSpace(r.AlternativePhone)) r.AlternativePhone = NormalizePhone(r.AlternativePhone);
        if (!string.IsNullOrWhiteSpace(r.CustomerCode) && r.CustomerCode != c.CustomerCode)
        {
            var dup = await _db.Customers.AnyAsync(x => x.Id != id && x.CustomerCode == r.CustomerCode && x.BusinessProfileId == c.BusinessProfileId && !x.IsDeleted);
            if (dup) throw new InvalidOperationException("Customer code already exists");
        }
        c.BusinessProfileId = r.BusinessProfileId ?? c.BusinessProfileId;
        c.CustomerCode = r.CustomerCode ?? c.CustomerCode;
        c.FullName = r.FullName; c.BusinessName = r.BusinessName; c.CustomerType = r.CustomerType;
        c.Phone = r.Phone; c.AlternativePhone = r.AlternativePhone; c.Email = r.Email; c.Tin = r.Tin;
        c.Region = r.Region; c.Zone = r.Zone; c.Woreda = r.Woreda; c.Kebele = r.Kebele; c.City = r.City;
        c.SubCity = r.SubCity; c.StreetAddress = r.StreetAddress; c.Address = r.Address; c.CreditLimit = r.CreditLimit;
        // OutstandingBalance not modified here
        c.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Map(c);
    }

    public async Task DeleteAsync(Guid id)
    {
        var c = await _db.Customers.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException("Customer not found");
        var hasHistory = await _db.Sales.AnyAsync(s => s.CustomerId == id) ||
                         await _db.Payments.AnyAsync(p => p.CustomerId == id) ||
                         await _db.Returns.AnyAsync(r => r.Sale != null && r.Sale.CustomerId == id);
        if (hasHistory) throw new InvalidOperationException("Customer has financial history; deactivate instead");
        c.IsDeleted = true; c.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task SetStatusAsync(Guid id, bool isActive)
    {
        var c = await _db.Customers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted) ?? throw new KeyNotFoundException("Customer not found");
        c.IsActive = isActive;
        c.Status = isActive ? CustomerStatus.Active : CustomerStatus.Inactive;
        c.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<List<CustomerDto>> SearchAsync(string term)
    {
        var s = term.ToLower();
        var items = await _db.Customers.Where(c => !c.IsDeleted && (c.FullName.ToLower().Contains(s) || c.Phone.Contains(s))).Take(20).ToListAsync();
        return items.Select(Map).ToList();
    }

    public async Task<CustomerStatsDto> GetStatisticsAsync(List<Guid>? allowedBranchIds = null, Guid? businessId = null)
    {
        var q = BaseQuery(allowedBranchIds);
        if (businessId.HasValue) q = q.Where(c => c.BusinessProfileId == businessId.Value);
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return new CustomerStatsDto
        {
            Total = await q.CountAsync(),
            Active = await q.CountAsync(c => c.IsActive),
            Inactive = await q.CountAsync(c => !c.IsActive),
            NewThisMonth = await q.CountAsync(c => c.CreatedAt >= monthStart),
            WithOutstanding = await q.CountAsync(c => c.OutstandingBalance > 0),
            TotalOutstanding = await q.SumAsync(c => (decimal?)c.OutstandingBalance) ?? 0
        };
    }

    public async Task<CustomerBalanceDto> GetBalanceAsync(Guid id)
    {
        var c = await _db.Customers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted) ?? throw new KeyNotFoundException("Customer not found");
        return new CustomerBalanceDto { CustomerId = c.Id, CreditLimit = c.CreditLimit, OutstandingBalance = c.OutstandingBalance, AvailableCredit = c.CreditLimit - c.OutstandingBalance };
    }

    public async Task<CustomerTransactionsDto> GetTransactionsAsync(Guid id)
    {
        var items = new List<CustomerTransactionDto>();
        var sales = await _db.Sales.Where(s => s.CustomerId == id).OrderByDescending(s => s.SaleDate).ToListAsync();
        foreach (var s in sales)
            items.Add(new CustomerTransactionDto { Type = "Sale", Reference = s.InvoiceNumber, Date = s.SaleDate, Amount = s.TotalAmount, Status = s.Status.ToString() });
        var payments = await _db.Payments.Where(p => p.CustomerId == id).OrderByDescending(p => p.PaymentDate).ToListAsync();
        foreach (var p in payments)
            items.Add(new CustomerTransactionDto { Type = "Payment", Reference = p.PaymentNumber, Date = p.PaymentDate, Amount = p.Amount, Status = p.Status.ToString() });
        var returns = await _db.Returns.Where(r => r.Sale != null && r.Sale.CustomerId == id).OrderByDescending(r => r.ReturnDate).ToListAsync();
        foreach (var r in returns)
            items.Add(new CustomerTransactionDto { Type = "Return", Reference = r.ReturnNumber, Date = r.ReturnDate, Amount = r.TotalAmount, Status = r.Status.ToString() });
        items = items.OrderByDescending(i => i.Date).ToList();
        return new CustomerTransactionsDto { CustomerId = id, Items = items };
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

    private static CustomerDto Map(Customer c) => new()
    {
        Id = c.Id, BusinessProfileId = c.BusinessProfileId, CustomerCode = c.CustomerCode, FullName = c.FullName, BusinessName = c.BusinessName, CustomerType = c.CustomerType,
        Phone = c.Phone, AlternativePhone = c.AlternativePhone, Email = c.Email, Tin = c.Tin,
        Region = c.Region, Zone = c.Zone, Woreda = c.Woreda, Kebele = c.Kebele, City = c.City,
        SubCity = c.SubCity, StreetAddress = c.StreetAddress, Address = c.Address, RegistrationDate = c.RegistrationDate,
        CreditLimit = c.CreditLimit, OutstandingBalance = c.OutstandingBalance, AvailableCredit = c.CreditLimit - c.OutstandingBalance,
        IsActive = c.IsActive, Status = c.Status.ToString()
    };
}
