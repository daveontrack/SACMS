using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Infrastructure.Identity;

namespace SCMS.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IApplicationDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<BranchUser> BranchUsers => Set<BranchUser>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseCategoryEntity> ExpenseCategories => Set<ExpenseCategoryEntity>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<FinancialPeriod> FinancialPeriods => Set<FinancialPeriod>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();
    public DbSet<CashBankAccount> CashBankAccounts => Set<CashBankAccount>();
    public DbSet<CashBankTransaction> CashBankTransactions => Set<CashBankTransaction>();
    public DbSet<CashBankReconciliation> CashBankReconciliations => Set<CashBankReconciliation>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<Return> Returns => Set<Return>();
    public DbSet<ReturnItem> ReturnItems => Set<ReturnItem>();
    public DbSet<BusinessSetting> BusinessSettings => Set<BusinessSetting>();
    public DbSet<BusinessProfile> BusinessProfiles => Set<BusinessProfile>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Decimal precision for money
        foreach (var prop in builder.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
        {
            if (prop.ClrType == typeof(decimal) || prop.ClrType == typeof(decimal?))
            {
                prop.SetPrecision(18);
                prop.SetScale(2);
            }
        }

        // Customer
        builder.Entity<Customer>(e =>
        {
            e.HasIndex(x => x.Phone);
            e.HasIndex(x => x.FullName);
            e.HasIndex(x => new { x.BusinessProfileId, x.CustomerCode }).IsUnique().HasFilter("\"CustomerCode\" IS NOT NULL");
            e.HasIndex(x => x.BusinessProfileId);
            e.HasIndex(x => x.CustomerType);
            e.HasIndex(x => x.IsActive);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.Cascade);
        });
        // Supplier
        builder.Entity<Supplier>(e =>
        {
            e.HasIndex(x => x.Phone);
            e.HasIndex(x => x.SupplierName);
            e.HasIndex(x => new { x.BusinessProfileId, x.SupplierCode }).IsUnique().HasFilter("\"SupplierCode\" IS NOT NULL");
            e.HasIndex(x => x.BusinessProfileId);
            e.HasIndex(x => x.SupplierType);
            e.HasIndex(x => x.IsActive);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.Cascade);
        });
        // Category self-ref
        builder.Entity<Category>(e =>
        {
            e.HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        });
        // Product
        builder.Entity<Product>(e =>
        {
            e.HasIndex(x => x.Sku).IsUnique().HasFilter("\"Sku\" IS NOT NULL");
            e.HasIndex(x => x.Barcode).IsUnique().HasFilter("\"Barcode\" IS NOT NULL");
            e.HasOne(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Brand).WithMany(x => x.Products).HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);
        });
        // Sale
        builder.Entity<Sale>(e =>
        {
            e.HasIndex(x => x.InvoiceNumber).IsUnique();
            e.HasOne(x => x.Customer).WithMany(x => x.Sales).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Items).WithOne(x => x.Sale).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Payments).WithOne(x => x.Sale).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Returns).WithOne(x => x.Sale).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        });
        // SaleItem
        builder.Entity<SaleItem>(e =>
        {
            e.HasOne(x => x.Product).WithMany(x => x.SaleItems).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        // Purchase
        builder.Entity<Purchase>(e =>
        {
            e.HasIndex(x => x.PurchaseNumber).IsUnique();
            e.HasOne(x => x.Supplier).WithMany(x => x.Purchases).HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Items).WithOne(x => x.Purchase).HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Payments).WithOne(x => x.Purchase).HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.SetNull);
        });
        // PurchaseItem
        builder.Entity<PurchaseItem>(e =>
        {
            e.HasOne(x => x.Product).WithMany(x => x.PurchaseItems).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        // Payment
        builder.Entity<Payment>(e =>
        {
            e.HasIndex(x => x.PaymentNumber).IsUnique();
            e.HasOne(x => x.Customer).WithMany(x => x.Payments).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Supplier).WithMany(x => x.Payments).HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.SetNull);
        });
        // Expense
        builder.Entity<Expense>(e =>
        {
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);
        });
        // InventoryTransaction
        builder.Entity<InventoryTransaction>(e =>
        {
            e.HasOne(x => x.Product).WithMany(x => x.InventoryTransactions).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        // Return
        builder.Entity<Return>(e =>
        {
            e.HasIndex(x => x.ReturnNumber).IsUnique();
            e.HasMany(x => x.Items).WithOne(x => x.Return).HasForeignKey(x => x.ReturnId).OnDelete(DeleteBehavior.Cascade);
        });
        // ReturnItem
        builder.Entity<ReturnItem>(e =>
        {
            e.HasOne(x => x.SaleItem).WithMany().HasForeignKey(x => x.SaleItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Product).WithMany(x => x.ReturnItems).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        // RefreshToken
        builder.Entity<RefreshToken>(e =>
        {
            e.HasIndex(x => x.Token).IsUnique();
        });
        // AuditLog
        builder.Entity<AuditLog>(e =>
        {
            e.HasIndex(x => x.Timestamp);
        });
        // BusinessSetting
        builder.Entity<BusinessSetting>(e =>
        {
            e.HasIndex(x => x.Key).IsUnique();
        });
        // Branch
        builder.Entity<Branch>(e =>
        {
            e.HasIndex(x => new { x.BusinessProfileId, x.Code }).IsUnique().HasFilter("\"Code\" IS NOT NULL");
            e.HasIndex(x => x.BusinessProfileId);
            e.HasIndex(x => x.Region);
            e.HasIndex(x => x.IsActive);
            e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.Cascade);
            // one main branch per business (filtered unique index)
            e.HasIndex(x => x.BusinessProfileId).IsUnique().HasFilter("\"IsMainBranch\" = TRUE");
        });
        // Purchase BusinessProfile
        builder.Entity<Purchase>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        // Sale BusinessProfile
        builder.Entity<Sale>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        // Return BusinessProfile
        builder.Entity<Return>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<Return>(e => e.Property(x => x.RowVersion).IsRowVersion());
        // Expense BusinessProfile
        builder.Entity<Expense>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<Notification>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<OutboxMessage>(e => e.HasIndex(o => o.IdempotencyKey).IsUnique());
        // Accounting FKs
        builder.Entity<Account>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<Account>(e => e.HasOne(x => x.ParentAccount).WithMany().HasForeignKey(x => x.ParentAccountId).OnDelete(DeleteBehavior.Restrict));
        builder.Entity<FinancialPeriod>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<JournalEntry>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<JournalEntry>(e => e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<JournalEntryLine>(e => e.HasOne(x => x.JournalEntry).WithMany(l => l.Lines).HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Cascade));
        builder.Entity<JournalEntryLine>(e => e.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict));
        builder.Entity<CashBankAccount>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<CashBankTransaction>(e => e.HasOne(x => x.CashBankAccount).WithMany().HasForeignKey(x => x.CashBankAccountId).OnDelete(DeleteBehavior.Cascade));
        builder.Entity<CashBankReconciliation>(e => e.HasOne(x => x.CashBankAccount).WithMany().HasForeignKey(x => x.CashBankAccountId).OnDelete(DeleteBehavior.Cascade));
        builder.Entity<Expense>(e => e.HasOne(x => x.CategoryRef).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<ExpenseCategoryEntity>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        // Payment Expense
        builder.Entity<Payment>(e => e.HasOne(x => x.Expense).WithMany().HasForeignKey(x => x.ExpenseId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<Return>(e => e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull));
        // BranchUser
        builder.Entity<BranchUser>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.UserId }).IsUnique();
            e.HasOne(x => x.Branch).WithMany(x => x.BranchUsers).HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Cascade);
        });
        // PaymentAllocation
        builder.Entity<PaymentAllocation>(e =>
        {
            e.HasOne(x => x.Payment).WithMany(x => x.Allocations).HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Purchase).WithMany().HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        });
        // BusinessSetting BusinessProfile
        builder.Entity<BusinessSetting>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.Cascade));
        // ApplicationUser BusinessProfile
        builder.Entity<ApplicationUser>(e =>
        {
            e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull);
        });
        // Product/Category/Brand BusinessProfile
        builder.Entity<Product>(e =>
        {
            e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.BusinessProfileId, x.Sku }).IsUnique().HasFilter("\"Sku\" IS NOT NULL");
            e.HasIndex(x => new { x.BusinessProfileId, x.Barcode }).IsUnique().HasFilter("\"Barcode\" IS NOT NULL");
            e.Property(x => x.RowVersion).IsRowVersion();
        });
        builder.Entity<Category>(e =>
        {
            e.HasIndex(x => new { x.BusinessProfileId, x.Name }).IsUnique().HasFilter("\"IsDeleted\" = false");
        });
        builder.Entity<Brand>(e =>
        {
            e.HasIndex(x => new { x.BusinessProfileId, x.Name }).IsUnique().HasFilter("\"IsDeleted\" = false");
        });
        builder.Entity<Product>(e => e.HasOne(x => x.BusinessProfile).WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<Category>(e => e.HasOne<BusinessProfile>().WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
        builder.Entity<Brand>(e => e.HasOne<BusinessProfile>().WithMany().HasForeignKey(x => x.BusinessProfileId).OnDelete(DeleteBehavior.SetNull));
    }
}
