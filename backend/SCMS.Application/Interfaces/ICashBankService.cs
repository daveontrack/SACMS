namespace SCMS.Application.Interfaces;

public interface ICashBankService
{
    Task<List<CashBankAccountDto>> GetAllAsync(Guid? businessId = null);
    Task<CashBankAccountDto> CreateAsync(CreateCashBankAccountRequest r, Guid? businessId = null);
    Task<List<CashBankTransactionDto>> GetTransactionsAsync(Guid accountId);
    Task<CashBankTransactionDto> RecordAsync(Guid accountId, CreateCashBankTransactionRequest r);
    Task ReconcileAsync(Guid transactionId);
    Task TransferAsync(Guid fromId, Guid toId, decimal amount, string? reference);
    Task<decimal> GetBalanceAsync(Guid accountId);
    Task<List<CashBankReconciliationDto>> GetReconciliationsAsync(Guid accountId);
    Task<CashBankReconciliationDto> CreateReconciliationAsync(Guid accountId, CreateReconciliationRequest r);
}

public class CashBankAccountDto { public Guid Id { get; set; } public string Name { get; set; } = string.Empty; public string? AccountNumber { get; set; } public int Type { get; set; } public decimal OpeningBalance { get; set; } public bool IsActive { get; set; } public decimal Balance { get; set; } }
public class CreateCashBankAccountRequest { public string Name { get; set; } = string.Empty; public string? AccountNumber { get; set; } public int Type { get; set; } public decimal OpeningBalance { get; set; } }
public class CashBankTransactionDto { public Guid Id { get; set; } public int Type { get; set; } public decimal Amount { get; set; } public string? Reference { get; set; } public DateTime TransactionDate { get; set; } public bool Reconciled { get; set; } }
public class CreateCashBankTransactionRequest { public int Type { get; set; } public decimal Amount { get; set; } public string? Reference { get; set; } }

public class CashBankReconciliationDto { public Guid Id { get; set; } public DateTime PeriodStart { get; set; } public DateTime PeriodEnd { get; set; } public decimal StatementBalance { get; set; } public decimal BookBalance { get; set; } public decimal Difference { get; set; } public bool IsFinalized { get; set; } }
public class CreateReconciliationRequest { public DateTime PeriodStart { get; set; } public DateTime PeriodEnd { get; set; } public decimal StatementBalance { get; set; } }
