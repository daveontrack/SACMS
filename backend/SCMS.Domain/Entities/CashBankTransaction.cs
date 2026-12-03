using SCMS.Domain.Common;

namespace SCMS.Domain.Entities;

public enum CashBankTransactionType { Deposit, Withdrawal, TransferIn, TransferOut }

public class CashBankTransaction : BaseEntity
{
    public Guid CashBankAccountId { get; set; }
    public CashBankAccount CashBankAccount { get; set; } = null!;
    public CashBankTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public string? Reference { get; set; }
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public bool Reconciled { get; set; } = false;
    public Guid? RelatedAccountId { get; set; }
}