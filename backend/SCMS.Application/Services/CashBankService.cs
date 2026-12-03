using Microsoft.EntityFrameworkCore;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;

namespace SCMS.Application.Services;

public class CashBankService : ICashBankService
{
    private readonly IApplicationDbContext _db;
    public CashBankService(IApplicationDbContext db) { _db = db; }

    public async Task<List<CashBankAccountDto>> GetAllAsync(Guid? businessId = null)
    {
        var q = _db.CashBankAccounts.AsQueryable();
        if (businessId.HasValue) q = q.Where(a => a.BusinessProfileId == businessId.Value);
        var list = await q.ToListAsync();
        var result = new List<CashBankAccountDto>();
        foreach (var a in list)
        {
            var bal = await GetBalanceAsync(a.Id);
            result.Add(new CashBankAccountDto { Id = a.Id, Name = a.Name, AccountNumber = a.AccountNumber, Type = (int)a.Type, OpeningBalance = a.OpeningBalance, IsActive = a.IsActive, Balance = bal });
        }
        return result;
    }

    public async Task<CashBankAccountDto> CreateAsync(CreateCashBankAccountRequest r, Guid? businessId = null)
    {
        var a = new CashBankAccount { BusinessProfileId = businessId, Name = r.Name, AccountNumber = r.AccountNumber, Type = (CashBankType)r.Type, OpeningBalance = r.OpeningBalance, IsActive = true };
        _db.CashBankAccounts.Add(a);
        await _db.SaveChangesAsync();
        return new CashBankAccountDto { Id = a.Id, Name = a.Name, AccountNumber = a.AccountNumber, Type = (int)a.Type, OpeningBalance = a.OpeningBalance, IsActive = a.IsActive, Balance = a.OpeningBalance };
    }

    public async Task<List<CashBankTransactionDto>> GetTransactionsAsync(Guid accountId)
    {
        var list = await _db.CashBankTransactions.Where(t => t.CashBankAccountId == accountId).OrderByDescending(t => t.TransactionDate).ToListAsync();
        return list.Select(t => new CashBankTransactionDto { Id = t.Id, Type = (int)t.Type, Amount = t.Amount, Reference = t.Reference, TransactionDate = t.TransactionDate, Reconciled = t.Reconciled }).ToList();
    }

    public async Task<CashBankTransactionDto> RecordAsync(Guid accountId, CreateCashBankTransactionRequest r)
    {
        var t = new CashBankTransaction { CashBankAccountId = accountId, Type = (CashBankTransactionType)r.Type, Amount = r.Amount, Reference = r.Reference };
        _db.CashBankTransactions.Add(t);
        await _db.SaveChangesAsync();
        return new CashBankTransactionDto { Id = t.Id, Type = (int)t.Type, Amount = t.Amount, Reference = t.Reference, TransactionDate = t.TransactionDate, Reconciled = t.Reconciled };
    }

    public async Task ReconcileAsync(Guid transactionId)
    {
        var t = await _db.CashBankTransactions.FindAsync(transactionId);
        if (t == null) throw new KeyNotFoundException("Transaction not found");
        t.Reconciled = true;
        await _db.SaveChangesAsync();
    }

    public async Task TransferAsync(Guid fromId, Guid toId, decimal amount, string? reference)
    {
        var outTx = new CashBankTransaction { CashBankAccountId = fromId, Type = CashBankTransactionType.TransferOut, Amount = amount, Reference = reference };
        var inTx = new CashBankTransaction { CashBankAccountId = toId, Type = CashBankTransactionType.TransferIn, Amount = amount, Reference = reference };
        _db.CashBankTransactions.Add(outTx);
        _db.CashBankTransactions.Add(inTx);
        await _db.SaveChangesAsync();
    }

    public async Task<decimal> GetBalanceAsync(Guid accountId)
    {
        var acc = await _db.CashBankAccounts.FindAsync(accountId);
        if (acc == null) return 0;
        var txs = await _db.CashBankTransactions.Where(t => t.CashBankAccountId == accountId).ToListAsync();
        var delta = txs.Sum(t => t.Type switch
        {
            CashBankTransactionType.Deposit or CashBankTransactionType.TransferIn => t.Amount,
            CashBankTransactionType.Withdrawal or CashBankTransactionType.TransferOut => -t.Amount,
            _ => 0
        });
        return acc.OpeningBalance + delta;
    }

    public async Task<List<CashBankReconciliationDto>> GetReconciliationsAsync(Guid accountId)
    {
        var list = await _db.CashBankReconciliations.Where(r => r.CashBankAccountId == accountId).OrderByDescending(r => r.PeriodEnd).ToListAsync();
        return list.Select(r => new CashBankReconciliationDto { Id = r.Id, PeriodStart = r.PeriodStart, PeriodEnd = r.PeriodEnd, StatementBalance = r.StatementBalance, BookBalance = r.BookBalance, Difference = r.Difference, IsFinalized = r.IsFinalized }).ToList();
    }

    public async Task<CashBankReconciliationDto> CreateReconciliationAsync(Guid accountId, CreateReconciliationRequest r)
    {
        var book = await GetBalanceAsync(accountId);
        var rec = new CashBankReconciliation { CashBankAccountId = accountId, PeriodStart = r.PeriodStart, PeriodEnd = r.PeriodEnd, StatementBalance = r.StatementBalance, BookBalance = book, Difference = r.StatementBalance - book };
        _db.CashBankReconciliations.Add(rec);
        await _db.SaveChangesAsync();
        return new CashBankReconciliationDto { Id = rec.Id, PeriodStart = rec.PeriodStart, PeriodEnd = rec.PeriodEnd, StatementBalance = rec.StatementBalance, BookBalance = rec.BookBalance, Difference = rec.Difference, IsFinalized = rec.IsFinalized };
    }
}