using SCMS.Domain.Common;

namespace SCMS.Domain.Entities;

public class CashBankReconciliation : BaseEntity
{
    public Guid CashBankAccountId { get; set; }
    public CashBankAccount CashBankAccount { get; set; } = null!;
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal StatementBalance { get; set; }
    public decimal BookBalance { get; set; }
    public decimal Difference { get; set; }
    public bool IsFinalized { get; set; } = false;
}