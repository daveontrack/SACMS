using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SCMS.Domain.Entities;

namespace SCMS.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Branch> Branches { get; }
    DbSet<BranchUser> BranchUsers { get; }
    DbSet<Customer> Customers { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<Category> Categories { get; }
    DbSet<Brand> Brands { get; }
    DbSet<Product> Products { get; }
    DbSet<Sale> Sales { get; }
    DbSet<SaleItem> SaleItems { get; }
    DbSet<Purchase> Purchases { get; }
    DbSet<PurchaseItem> PurchaseItems { get; }
    DbSet<Payment> Payments { get; }
    DbSet<PaymentAllocation> PaymentAllocations { get; }
    DbSet<Expense> Expenses { get; }
    DbSet<ExpenseCategoryEntity> ExpenseCategories { get; }
    DbSet<Account> Accounts { get; }
    DbSet<FinancialPeriod> FinancialPeriods { get; }
    DbSet<JournalEntry> JournalEntries { get; }
    DbSet<JournalEntryLine> JournalEntryLines { get; }
    DbSet<CashBankAccount> CashBankAccounts { get; }
    DbSet<CashBankTransaction> CashBankTransactions { get; }
    DbSet<CashBankReconciliation> CashBankReconciliations { get; }
    DbSet<InventoryTransaction> InventoryTransactions { get; }
    DbSet<Return> Returns { get; }
    DbSet<ReturnItem> ReturnItems { get; }
    DbSet<BusinessSetting> BusinessSettings { get; }
    DbSet<BusinessProfile> BusinessProfiles { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    DatabaseFacade Database { get; }
}
