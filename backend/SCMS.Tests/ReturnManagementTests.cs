using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Returns;
using SCMS.Application.Services;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Tests;

public class ReturnManagementTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Create_Return_Validates_Quantity()
    {
        using var db = CreateDb();
        var customer = new Customer { FullName = "C", Phone = "0911", IsActive = true };
        db.Customers.Add(customer);
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var sale = new Sale { InvoiceNumber = "INV1", CustomerId = customer.Id, Status = SaleStatus.Completed, TotalAmount = 200 };
        db.Sales.Add(sale);
        await db.SaveChangesAsync();
        var saleItem = new SaleItem { SaleId = sale.Id, ProductId = product.Id, Quantity = 10, UnitPrice = 20, Total = 200, AppliedTaxRate = 0 };
        db.SaleItems.Add(saleItem);
        await db.SaveChangesAsync();
        sale.Items.Add(saleItem);
        await db.SaveChangesAsync();

        var svc = new ReturnService(db);
        var ret = await svc.CreateAsync(new CreateReturnRequest { SaleId = sale.Id, Items = new List<ReturnItemRequest> { new() { SaleItemId = saleItem.Id, Quantity = 3, Condition = ReturnCondition.Restockable } } }, Guid.NewGuid());
        Assert.Equal(3, ret.Items.First().Quantity);

        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(new CreateReturnRequest { SaleId = sale.Id, Items = new List<ReturnItemRequest> { new() { SaleItemId = saleItem.Id, Quantity = 8, Condition = ReturnCondition.Restockable } } }, Guid.NewGuid()));
    }

    [Fact]
    public async Task Duplicate_Approval_Prevented()
    {
        using var db = CreateDb();
        var sale = new Sale { InvoiceNumber = "INV3", Status = SaleStatus.Completed, TotalAmount = 100 };
        db.Sales.Add(sale);
        await db.SaveChangesAsync();
        var si = new SaleItem { SaleId = sale.Id, ProductId = Guid.NewGuid(), Quantity = 5, UnitPrice = 20, Total = 100, AppliedTaxRate = 0 };
        db.SaleItems.Add(si);
        await db.SaveChangesAsync();
        sale.Items.Add(si);
        await db.SaveChangesAsync();
        var svc = new ReturnService(db);
        var ret = await svc.CreateAsync(new CreateReturnRequest { SaleId = sale.Id, Items = new List<ReturnItemRequest> { new() { SaleItemId = si.Id, Quantity = 2, Condition = ReturnCondition.Restockable } } }, Guid.NewGuid());
        await svc.ApproveAsync(ret.Id, Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.ApproveAsync(ret.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task Refund_Exceeds_Approved_Throws()
    {
        using var db = CreateDb();
        var sale = new Sale { InvoiceNumber = "INV4", Status = SaleStatus.Completed, TotalAmount = 100 };
        db.Sales.Add(sale);
        await db.SaveChangesAsync();
        var si = new SaleItem { SaleId = sale.Id, ProductId = Guid.NewGuid(), Quantity = 5, UnitPrice = 20, Total = 100, AppliedTaxRate = 0 };
        db.SaleItems.Add(si);
        await db.SaveChangesAsync();
        sale.Items.Add(si);
        await db.SaveChangesAsync();
        var svc = new ReturnService(db);
        var ret = await svc.CreateAsync(new CreateReturnRequest { SaleId = sale.Id, Items = new List<ReturnItemRequest> { new() { SaleItemId = si.Id, Quantity = 2, Condition = ReturnCondition.Restockable } } }, Guid.NewGuid());
        await svc.ApproveAsync(ret.Id, Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.RefundAsync(ret.Id, new CreateRefundRequest { Amount = ret.TotalAmount + 10, Method = PaymentMethod.Cash }, Guid.NewGuid()));
    }

    [Fact]
    public async Task Cancelled_Sale_Cannot_Return()
    {
        using var db = CreateDb();
        var sale = new Sale { InvoiceNumber = "INV2", Status = SaleStatus.Cancelled, TotalAmount = 100 };
        db.Sales.Add(sale);
        await db.SaveChangesAsync();
        var svc = new ReturnService(db);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(new CreateReturnRequest { SaleId = sale.Id, Items = new List<ReturnItemRequest>() }, Guid.NewGuid()));
    }
}