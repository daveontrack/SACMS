using SCMS.Domain.Common;

namespace SCMS.Domain.Entities;

public enum CashBankType { Cash, Bank }

public class CashBankAccount : BaseEntity
{
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? AccountNumber { get; set; }
    public CashBankType Type { get; set; } = CashBankType.Cash;
    public decimal OpeningBalance { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}