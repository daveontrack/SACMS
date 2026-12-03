using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Customers;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;
using SCMS.Application.Services;

namespace SCMS.Tests;

public class CustomerServiceTests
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
        var svc = new CustomerService(db);
        var c = await svc.CreateAsync(new CreateCustomerRequest { FullName = "Abebe", Phone = "0911000000", CreditLimit = 100 });
        var got = await svc.GetByIdAsync(c.Id);
        Assert.NotNull(got);
        Assert.Equal("Abebe", got!.FullName);
    }

    [Fact]
    public async Task Duplicate_Code_Rejected()
    {
        using var db = CreateDb();
        var svc = new CustomerService(db);
        await svc.CreateAsync(new CreateCustomerRequest { FullName = "A", Phone = "0911000000", CustomerCode = "C1" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(new CreateCustomerRequest { FullName = "B", Phone = "0911000001", CustomerCode = "C1" }));
    }

    [Fact]
    public async Task Update_Does_Not_Change_Balance()
    {
        using var db = CreateDb();
        var svc = new CustomerService(db);
        var c = await svc.CreateAsync(new CreateCustomerRequest { FullName = "A", Phone = "0911000000", CreditLimit = 100 });
        // manually set balance
        var entity = await db.Customers.FindAsync(c.Id);
        entity!.OutstandingBalance = 50;
        await db.SaveChangesAsync();
        await svc.UpdateAsync(c.Id, new UpdateCustomerRequest { FullName = "A2", Phone = "0911000000", CreditLimit = 200 });
        var got = await svc.GetByIdAsync(c.Id);
        Assert.Equal(50, got!.OutstandingBalance);
        Assert.Equal(200, got.CreditLimit);
    }

    [Fact]
    public async Task CreditLimit_Negative_Rejected()
    {
        using var db = CreateDb();
        var svc = new CustomerService(db);
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CreateAsync(new CreateCustomerRequest { FullName = "A", Phone = "0911000000", CreditLimit = -1 }));
    }

    [Fact]
    public async Task GetBalance_AvailableCredit()
    {
        using var db = CreateDb();
        var svc = new CustomerService(db);
        var c = await svc.CreateAsync(new CreateCustomerRequest { FullName = "A", Phone = "0911000000", CreditLimit = 100 });
        var entity = await db.Customers.FindAsync(c.Id);
        entity!.OutstandingBalance = 30;
        await db.SaveChangesAsync();
        var bal = await svc.GetBalanceAsync(c.Id);
        Assert.Equal(100, bal.CreditLimit);
        Assert.Equal(30, bal.OutstandingBalance);
        Assert.Equal(70, bal.AvailableCredit);
    }

    [Fact]
    public async Task Transactions_Includes_Sale_And_Payment()
    {
        using var db = CreateDb();
        var cust = new Customer { FullName = "A", Phone = "0911", IsActive = true };
        db.Customers.Add(cust);
        var sale = new Sale { InvoiceNumber = "INV-1", CustomerId = cust.Id, SaleDate = DateTime.UtcNow, TotalAmount = 50, Status = SaleStatus.Completed };
        db.Sales.Add(sale);
        var pay = new Payment { PaymentNumber = "PAY-1", CustomerId = cust.Id, Amount = 20, PaymentDate = DateTime.UtcNow, Status = PaymentStatus.Paid };
        db.Payments.Add(pay);
        await db.SaveChangesAsync();
        var svc = new CustomerService(db);
        var tx = await svc.GetTransactionsAsync(cust.Id);
        Assert.Equal(2, tx.Items.Count);
    }
}
