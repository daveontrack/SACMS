using SCMS.Application.DTOs.Common;

namespace SCMS.Application.Interfaces;

public interface IAccountingService
{
    Task<List<AccountDto>> GetAccountsAsync(Guid? businessId = null);
    Task<AccountDto> CreateAccountAsync(CreateAccountRequest r, Guid? businessId = null);
    Task<AccountDto> UpdateAccountAsync(Guid id, CreateAccountRequest r, Guid? businessId = null);
    Task DeleteAccountAsync(Guid id, Guid? businessId = null);
    Task SeedDefaultAccountsAsync(Guid? businessId);
    Task<List<FinancialPeriodDto>> GetPeriodsAsync(Guid? businessId = null);
    Task<FinancialPeriodDto> CreatePeriodAsync(CreateFinancialPeriodRequest r, Guid? businessId = null);
    Task ClosePeriodAsync(Guid id);
    Task<JournalEntryDto> CreateJournalEntryAsync(CreateJournalEntryRequest r, Guid userId, Guid? businessId = null);
    Task<List<JournalEntryDto>> GetJournalEntriesAsync(Guid? businessId = null);
    Task<object> TrialBalanceAsync(Guid? businessId = null);
    Task<object> ProfitAndLossAsync(Guid? businessId = null, DateTime? from = null, DateTime? to = null);
    Task<object> BalanceSheetAsync(Guid? businessId = null, DateTime? asOf = null);
    Task PostSaleJournalAsync(Guid saleId, Guid userId, Guid? businessId = null);
}

// DTOs
public class AccountDto { public Guid Id { get; set; } public string Code { get; set; } = string.Empty; public string Name { get; set; } = string.Empty; public string Type { get; set; } = string.Empty; public bool IsActive { get; set; } }
public class CreateAccountRequest { public string Code { get; set; } = string.Empty; public string Name { get; set; } = string.Empty; public int Type { get; set; } public string? Description { get; set; } }
public class JournalLineRequest { public Guid AccountId { get; set; } public decimal Debit { get; set; } public decimal Credit { get; set; } public string? Description { get; set; } }
public class CreateJournalEntryRequest { public DateTime? EntryDate { get; set; } public string? Description { get; set; } public string? SourceType { get; set; } public Guid? SourceId { get; set; } public List<JournalLineRequest> Lines { get; set; } = new(); }
public class JournalEntryDto { public Guid Id { get; set; } public string EntryNumber { get; set; } = string.Empty; public DateTime EntryDate { get; set; } public string? Description { get; set; } public bool IsPosted { get; set; } public List<JournalLineDto> Lines { get; set; } = new(); }
public class JournalLineDto { public Guid AccountId { get; set; } public decimal Debit { get; set; } public decimal Credit { get; set; } }
public class FinancialPeriodDto { public Guid Id { get; set; } public string Name { get; set; } = string.Empty; public DateTime StartDate { get; set; } public DateTime EndDate { get; set; } public bool IsClosed { get; set; } }
public class CreateFinancialPeriodRequest { public string Name { get; set; } = string.Empty; public DateTime StartDate { get; set; } public DateTime EndDate { get; set; } }
