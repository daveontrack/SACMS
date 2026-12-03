using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Suppliers;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;
using SCMS.Application.Services;

namespace SCMS.Tests;

public class SupplierServiceTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Create_And_Get()
    {
        using var db = CreateDb();
        var svc = new SupplierService(db);
        var s = await svc.CreateAsync(new CreateSupplierRequest { SupplierName = "Acme", Phone = "0911000000", CreditLimit = 100 });
        var got = await svc.GetByIdAsync(s.Id);
        Assert.NotNull(got);
        Assert.Equal("Acme", got!.SupplierName);
    }

    [Fact]
    public async Task Duplicate_Code_Rejected()
    {
        using var db = CreateDb();
        var svc = new SupplierService(db);
        await svc.CreateAsync(new CreateSupplierRequest { SupplierName = "A", Phone = "0911000000", SupplierCode = "S1" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(new CreateSupplierRequest { SupplierName = "B", Phone = "0911000001", SupplierCode = "S1" }));
    }

    [Fact]
    public async Task Update_Does_Not_Change_Balance()
    {
        using var db = CreateDb();
        var svc = new SupplierService(db);
        var s = await svc.CreateAsync(new CreateSupplierRequest { SupplierName = "A", Phone = "0911000000", CreditLimit = 100 });
        var entity = await db.Suppliers.FindAsync(s.Id);
        entity!.OutstandingBalance = 50;
        await db.SaveChangesAsync();
        await svc.UpdateAsync(s.Id, new UpdateSupplierRequest { SupplierName = "A2", Phone = "0911000000", CreditLimit = 200 });
        var got = await svc.GetByIdAsync(s.Id);
        Assert.Equal(50, got!.OutstandingBalance);
        Assert.Equal(200, got.CreditLimit);
    }

    [Fact]
    public async Task CreditLimit_Negative_Rejected()
    {
        using var db = CreateDb();
        var svc = new SupplierService(db);
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CreateAsync(new CreateSupplierRequest { SupplierName = "A", Phone = "0911000000", CreditLimit = -1 }));
    }

    [Fact]
    public async Task GetBalance_AvailableCredit()
    {
        using var db = CreateDb();
        var svc = new SupplierService(db);
        var s = await svc.CreateAsync(new CreateSupplierRequest { SupplierName = "A", Phone = "0911000000", CreditLimit = 100 });
        var entity = await db.Suppliers.FindAsync(s.Id);
        entity!.OutstandingBalance = 30;
        await db.SaveChangesAsync();
        var bal = await svc.GetBalanceAsync(s.Id);
        Assert.Equal(100, bal.CreditLimit);
        Assert.Equal(30, bal.OutstandingBalance);
        Assert.Equal(70, bal.AvailableCredit);
    }

    [Fact]
    public async Task Delete_Blocked_When_Purchase_Exists()
    {
        using var db = CreateDb();
        var svc = new SupplierService(db);
        var s = await svc.CreateAsync(new CreateSupplierRequest { SupplierName = "A", Phone = "0911000000" });
        db.Purchases.Add(new Purchase { SupplierId = s.Id, PurchaseNumber = "P1", PurchaseDate = DateTime.UtcNow, TotalAmount = 10, Status = PurchaseStatus.Received });
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DeleteAsync(s.Id));
    }

    [Fact]
    public async Task Transactions_Includes_Purchase_And_Payment()
    {
        using var db = CreateDb();
        var sup = new Supplier { SupplierName = "A", Phone = "0911", IsActive = true };
        db.Suppliers.Add(sup);
        db.Purchases.Add(new Purchase { SupplierId = sup.Id, PurchaseNumber = "P-1", PurchaseDate = DateTime.UtcNow, TotalAmount = 50, Status = PurchaseStatus.Received });
        db.Payments.Add(new Payment { SupplierId = sup.Id, PaymentNumber = "PAY-1", Amount = 20, PaymentDate = DateTime.UtcNow, Status = PaymentStatus.Paid });
        await db.SaveChangesAsync();
        var svc = new SupplierService(db);
        var tx = await svc.GetTransactionsAsync(sup.Id);
        Assert.Equal(2, tx.Items.Count);
    }
}