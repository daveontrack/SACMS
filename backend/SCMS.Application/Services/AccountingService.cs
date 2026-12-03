using Microsoft.EntityFrameworkCore;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Domain.Enums;

namespace SCMS.Application.Services;

public class AccountingService : IAccountingService
{
    private readonly IApplicationDbContext _db;
    public AccountingService(IApplicationDbContext db) { _db = db; }

    public async Task<List<AccountDto>> GetAccountsAsync(Guid? businessId = null)
    {
        var q = _db.Accounts.AsQueryable();
        if (businessId.HasValue) q = q.Where(a => a.BusinessProfileId == businessId.Value || a.BusinessProfileId == null);
        var list = await q.OrderBy(a => a.Code).ToListAsync();
        return list.Select(a => new AccountDto { Id = a.Id, Code = a.Code, Name = a.Name, Type = ((AccountType)a.Type).ToString(), IsActive = a.IsActive }).ToList();
    }

    public async Task<AccountDto> CreateAccountAsync(CreateAccountRequest r, Guid? businessId = null)
    {
        var dup = await _db.Accounts.AnyAsync(a => a.Code == r.Code && a.BusinessProfileId == businessId);
        if (dup) throw new InvalidOperationException("Duplicate account code");
        var acc = new Account { BusinessProfileId = businessId, Code = r.Code, Name = r.Name, Type = (AccountType)r.Type, Description = r.Description, IsActive = true };
        _db.Accounts.Add(acc);
        await _db.SaveChangesAsync();
        return new AccountDto { Id = acc.Id, Code = acc.Code, Name = acc.Name, Type = acc.Type.ToString(), IsActive = acc.IsActive };
    }

    public async Task<AccountDto> UpdateAccountAsync(Guid id, CreateAccountRequest r, Guid? businessId = null)
    {
        var acc = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == id && (businessId == null || a.BusinessProfileId == businessId));
        if (acc == null) throw new KeyNotFoundException("Account not found");
        acc.Name = r.Name; acc.Description = r.Description; acc.IsActive = true;
        await _db.SaveChangesAsync();
        return new AccountDto { Id = acc.Id, Code = acc.Code, Name = acc.Name, Type = acc.Type.ToString(), IsActive = acc.IsActive };
    }

    public async Task DeleteAccountAsync(Guid id, Guid? businessId = null)
    {
        var acc = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == id && (businessId == null || a.BusinessProfileId == businessId));
        if (acc == null) throw new KeyNotFoundException("Account not found");
        var used = await _db.JournalEntryLines.AnyAsync(l => l.AccountId == id);
        if (used) throw new InvalidOperationException("Account referenced by journal entries");
        _db.Accounts.Remove(acc);
        await _db.SaveChangesAsync();
    }

    public async Task SeedDefaultAccountsAsync(Guid? businessId)
    {
        if (await _db.Accounts.AnyAsync(a => a.BusinessProfileId == businessId)) return;
        var defaults = new[]
        {
            ("1000","Cash",AccountType.Asset),
            ("1100","Bank",AccountType.Asset),
            ("1200","Accounts Receivable",AccountType.Asset),
            ("1300","Inventory",AccountType.Asset),
            ("2000","Accounts Payable",AccountType.Liability),
            ("2100","VAT Payable",AccountType.Liability),
            ("3000","Owner Capital",AccountType.Equity),
            ("3100","Retained Earnings",AccountType.Equity),
            ("4000","Sales Revenue",AccountType.Revenue),
            ("5000","Cost of Goods Sold",AccountType.Expense),
            ("5100","Rent",AccountType.Expense),
            ("5200","Salaries",AccountType.Expense),
            ("5300","Utilities",AccountType.Expense),
        };
        foreach (var (code, name, type) in defaults)
        {
            _db.Accounts.Add(new Account { BusinessProfileId = businessId, Code = code, Name = name, Type = type, IsActive = true });
        }
        await _db.SaveChangesAsync();
    }

    public async Task<List<FinancialPeriodDto>> GetPeriodsAsync(Guid? businessId = null)
    {
        var q = _db.FinancialPeriods.AsQueryable();
        if (businessId.HasValue) q = q.Where(p => p.BusinessProfileId == businessId.Value);
        var list = await q.OrderByDescending(p => p.StartDate).ToListAsync();
        return list.Select(p => new FinancialPeriodDto { Id = p.Id, Name = p.Name, StartDate = p.StartDate, EndDate = p.EndDate, IsClosed = p.IsClosed }).ToList();
    }

    public async Task<FinancialPeriodDto> CreatePeriodAsync(CreateFinancialPeriodRequest r, Guid? businessId = null)
    {
        var overlap = await _db.FinancialPeriods.AnyAsync(p => p.BusinessProfileId == businessId && p.StartDate <= r.EndDate && p.EndDate >= r.StartDate);
        if (overlap) throw new InvalidOperationException("Overlapping period");
        var p = new FinancialPeriod { BusinessProfileId = businessId, Name = r.Name, StartDate = r.StartDate, EndDate = r.EndDate, IsClosed = false };
        _db.FinancialPeriods.Add(p);
        await _db.SaveChangesAsync();
        return new FinancialPeriodDto { Id = p.Id, Name = p.Name, StartDate = p.StartDate, EndDate = p.EndDate, IsClosed = p.IsClosed };
    }

    public async Task ClosePeriodAsync(Guid id)
    {
        var p = await _db.FinancialPeriods.FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) throw new KeyNotFoundException("Period not found");
        p.IsClosed = true;
        await _db.SaveChangesAsync();
    }

    public async Task<JournalEntryDto> CreateJournalEntryAsync(CreateJournalEntryRequest r, Guid userId, Guid? businessId = null)
    {
        if (r.Lines == null || r.Lines.Count < 2) throw new InvalidOperationException("At least two lines required");
        var totalDebit = r.Lines.Sum(l => l.Debit);
        var totalCredit = r.Lines.Sum(l => l.Credit);
        if (totalDebit != totalCredit) throw new InvalidOperationException("Debits must equal credits");
        if (r.Lines.Any(l => l.Debit < 0 || l.Credit < 0)) throw new InvalidOperationException("Amounts must be positive");
        if (r.Lines.Any(l => l.Debit == 0 && l.Credit == 0)) throw new InvalidOperationException("Empty line");
        // closed period check
        var ed = r.EntryDate ?? DateTime.UtcNow;
        var closed = await _db.FinancialPeriods.AnyAsync(p => p.BusinessProfileId == businessId && p.IsClosed && ed >= p.StartDate && ed <= p.EndDate);
        if (closed) throw new InvalidOperationException("Period is closed");
        // duplicate source posting check
        if (r.SourceId.HasValue && !string.IsNullOrWhiteSpace(r.SourceType))
        {
            var dup = await _db.JournalEntries.AnyAsync(j => j.SourceType == r.SourceType && j.SourceId == r.SourceId);
            if (dup) throw new InvalidOperationException("Source already posted");
        }
        var je = new JournalEntry
        {
            BusinessProfileId = businessId,
            EntryNumber = "JE-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),
            EntryDate = r.EntryDate ?? DateTime.UtcNow,
            Description = r.Description,
            SourceType = r.SourceType,
            SourceId = r.SourceId,
            IsPosted = true
        };
        foreach (var l in r.Lines)
        {
            je.Lines.Add(new JournalEntryLine { AccountId = l.AccountId, Debit = l.Debit, Credit = l.Credit, Description = l.Description });
        }
        _db.JournalEntries.Add(je);
        await _db.SaveChangesAsync();
        return new JournalEntryDto { Id = je.Id, EntryNumber = je.EntryNumber, EntryDate = je.EntryDate, Description = je.Description, IsPosted = je.IsPosted, Lines = je.Lines.Select(x => new JournalLineDto { AccountId = x.AccountId, Debit = x.Debit, Credit = x.Credit }).ToList() };
    }

    public async Task<List<JournalEntryDto>> GetJournalEntriesAsync(Guid? businessId = null)
    {
        var q = _db.JournalEntries.Include(j => j.Lines).AsQueryable();
        if (businessId.HasValue) q = q.Where(j => j.BusinessProfileId == businessId.Value);
        var list = await q.OrderByDescending(j => j.EntryDate).Take(100).ToListAsync();
        return list.Select(j => new JournalEntryDto { Id = j.Id, EntryNumber = j.EntryNumber, EntryDate = j.EntryDate, Description = j.Description, IsPosted = j.IsPosted, Lines = j.Lines.Select(x => new JournalLineDto { AccountId = x.AccountId, Debit = x.Debit, Credit = x.Credit }).ToList() }).ToList();
    }

    public async Task PostSaleJournalAsync(Guid saleId, Guid userId, Guid? businessId = null)
    {
        var sale = await _db.Sales.Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == saleId);
        if (sale == null) throw new KeyNotFoundException("Sale not found");
        // duplicate check
        var dup = await _db.JournalEntries.AnyAsync(j => j.SourceType == "Sale" && j.SourceId == saleId);
        if (dup) throw new InvalidOperationException("Sale already posted");
        var cashAcc = await _db.Accounts.FirstOrDefaultAsync(a => a.Code == "1000" && a.BusinessProfileId == businessId);
        var arAcc = await _db.Accounts.FirstOrDefaultAsync(a => a.Code == "1200" && a.BusinessProfileId == businessId);
        var revAcc = await _db.Accounts.FirstOrDefaultAsync(a => a.Code == "4000" && a.BusinessProfileId == businessId);
        var vatAcc = await _db.Accounts.FirstOrDefaultAsync(a => a.Code == "2100" && a.BusinessProfileId == businessId);
        var cogsAcc = await _db.Accounts.FirstOrDefaultAsync(a => a.Code == "5000" && a.BusinessProfileId == businessId);
        var invAcc = await _db.Accounts.FirstOrDefaultAsync(a => a.Code == "1300" && a.BusinessProfileId == businessId);
        if (cashAcc == null || arAcc == null || revAcc == null) throw new InvalidOperationException("Accounts not seeded");
        var lines = new List<JournalLineRequest>();
        var debitAcc = sale.Status == SaleStatus.Completed ? cashAcc.Id : arAcc.Id; // simplified
        lines.Add(new JournalLineRequest { AccountId = debitAcc, Debit = sale.TotalAmount });
        var tax = sale.Items.Sum(i => i.TaxAmount);
        var revenue = sale.TotalAmount - tax;
        lines.Add(new JournalLineRequest { AccountId = revAcc.Id, Credit = revenue });
        if (tax > 0 && vatAcc != null) lines.Add(new JournalLineRequest { AccountId = vatAcc.Id, Credit = tax });
        // COGS placeholder: not computed without cost; skip if no cost data
        await CreateJournalEntryAsync(new CreateJournalEntryRequest { SourceType = "Sale", SourceId = saleId, Description = $"Sale {sale.InvoiceNumber}", Lines = lines }, userId, businessId);
    }

    public async Task<object> ProfitAndLossAsync(Guid? businessId = null, DateTime? from = null, DateTime? to = null)
    {
        var q = _db.JournalEntryLines.Include(l => l.Account).Include(l => l.JournalEntry).AsQueryable();
        if (businessId.HasValue) q = q.Where(l => l.JournalEntry.BusinessProfileId == businessId.Value);
        if (from.HasValue) q = q.Where(l => l.JournalEntry.EntryDate >= from.Value);
        if (to.HasValue) q = q.Where(l => l.JournalEntry.EntryDate <= to.Value);
        var lines = await q.ToListAsync();
        var revenue = lines.Where(l => l.Account.Type == AccountType.Revenue).Sum(l => l.Credit - l.Debit);
        var expenses = lines.Where(l => l.Account.Type == AccountType.Expense).Sum(l => l.Debit - l.Credit);
        var cogs = lines.Where(l => l.Account.Code == "5000").Sum(l => l.Debit - l.Credit);
        return new { Revenue = revenue, Expenses = expenses, Cogs = cogs, GrossProfit = revenue - cogs, NetProfit = revenue - expenses };
    }

    public async Task<object> BalanceSheetAsync(Guid? businessId = null, DateTime? asOf = null)
    {
        var q = _db.JournalEntryLines.Include(l => l.Account).Include(l => l.JournalEntry).AsQueryable();
        if (businessId.HasValue) q = q.Where(l => l.JournalEntry.BusinessProfileId == businessId.Value);
        if (asOf.HasValue) q = q.Where(l => l.JournalEntry.EntryDate <= asOf.Value);
        var lines = await q.ToListAsync();
        var assets = lines.Where(l => l.Account.Type == AccountType.Asset).Sum(l => l.Debit - l.Credit);
        var liabilities = lines.Where(l => l.Account.Type == AccountType.Liability).Sum(l => l.Credit - l.Debit);
        var equity = lines.Where(l => l.Account.Type == AccountType.Equity).Sum(l => l.Credit - l.Debit);
        return new { Assets = assets, Liabilities = liabilities, Equity = equity, Balanced = assets == liabilities + equity };
    }

    public async Task<object> TrialBalanceAsync(Guid? businessId = null)
    {
        var q = _db.JournalEntryLines.Include(l => l.Account).Include(l => l.JournalEntry).AsQueryable();
        if (businessId.HasValue) q = q.Where(l => l.JournalEntry.BusinessProfileId == businessId.Value);
        var lines = await q.ToListAsync();
        var grouped = lines.GroupBy(l => l.Account).Select(g => new
        {
            AccountId = g.Key.Id,
            Code = g.Key.Code,
            Name = g.Key.Name,
            Type = g.Key.Type.ToString(),
            Debit = g.Sum(x => x.Debit),
            Credit = g.Sum(x => x.Credit),
            Balance = g.Sum(x => x.Debit) - g.Sum(x => x.Credit)
        }).ToList();
        return new { Accounts = grouped, TotalDebit = grouped.Sum(a => a.Debit), TotalCredit = grouped.Sum(a => a.Credit) };
    }
}