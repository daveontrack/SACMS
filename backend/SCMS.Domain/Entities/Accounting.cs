using SCMS.Domain.Common;

namespace SCMS.Domain.Entities;

public enum AccountType { Asset, Liability, Equity, Revenue, Expense }

public class Account : BaseEntity
{
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AccountType Type { get; set; }
    public Guid? ParentAccountId { get; set; }
    public Account? ParentAccount { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public class FinancialPeriod : BaseEntity
{
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsClosed { get; set; } = false;
}

public class JournalEntry : BaseEntity
{
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string EntryNumber { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; } = DateTime.UtcNow;
    public string? Description { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public bool IsPosted { get; set; } = false;
    public bool IsReversed { get; set; } = false;
    public Guid? ReversedById { get; set; }
    public ICollection<JournalEntryLine> Lines { get; set; } = new List<JournalEntryLine>();
}

public class JournalEntryLine : BaseEntity
{
    public Guid JournalEntryId { get; set; }
    public JournalEntry JournalEntry { get; set; } = null!;
    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public decimal Debit { get; set; } = 0;
    public decimal Credit { get; set; } = 0;
    public string? Description { get; set; }
}