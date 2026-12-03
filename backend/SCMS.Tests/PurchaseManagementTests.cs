using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Purchases;
using SCMS.Application.Services;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Tests;

public class PurchaseManagementTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Create_Purchase()
    {
        using var db = CreateDb();
        var supplier = new Supplier { SupplierName = "S", Phone = "0911", IsActive = true };
        db.Suppliers.Add(supplier);
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var svc = new PurchaseService(db);
        var p = await svc.CreateAsync(new CreatePurchaseRequest { SupplierId = supplier.Id, Items = new List<PurchaseItemRequest> { new() { ProductId = product.Id, Quantity = 2, UnitPrice = 10 } } }, Guid.NewGuid());
        Assert.NotNull(p);
        Assert.Equal(PurchaseStatus.Draft, p.Status);
        Assert.Equal(20, p.TotalAmount);
    }

    [Fact]
    public async Task Approve_And_Receive()
    {
        using var db = CreateDb();
        var supplier = new Supplier { SupplierName = "S", Phone = "0911", IsActive = true };
        db.Suppliers.Add(supplier);
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece, StockQuantity = 0 };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var svc = new PurchaseService(db);
        var p = await svc.CreateAsync(new CreatePurchaseRequest { SupplierId = supplier.Id, Items = new List<PurchaseItemRequest> { new() { ProductId = product.Id, Quantity = 5, UnitPrice = 10 } } }, Guid.NewGuid());
        await svc.ApproveAsync(p.Id, Guid.NewGuid());
        var itemId = p.Items.First().Id!.Value;
        var received = await svc.ReceiveAsync(new ReceivePurchaseRequest { PurchaseId = p.Id, Items = new List<ReceiveItem> { new() { PurchaseItemId = itemId, Quantity = 3 } } }, Guid.NewGuid());
        Assert.Equal(PurchaseStatus.PartiallyReceived, received.Status);
        var prod = await db.Products.FindAsync(product.Id);
        Assert.Equal(3, prod!.StockQuantity);
    }

    [Fact]
    public async Task Over_Receive_Prevented()
    {
        using var db = CreateDb();
        var supplier = new Supplier { SupplierName = "S", Phone = "0911", IsActive = true };
        db.Suppliers.Add(supplier);
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var svc = new PurchaseService(db);
        var p = await svc.CreateAsync(new CreatePurchaseRequest { SupplierId = supplier.Id, Items = new List<PurchaseItemRequest> { new() { ProductId = product.Id, Quantity = 5, UnitPrice = 10 } } }, Guid.NewGuid());
        await svc.ApproveAsync(p.Id, Guid.NewGuid());
        var itemId = p.Items.First().Id!.Value;
        await svc.ReceiveAsync(new ReceivePurchaseRequest { PurchaseId = p.Id, Items = new List<ReceiveItem> { new() { PurchaseItemId = itemId, Quantity = 5 } } }, Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.ReceiveAsync(new ReceivePurchaseRequest { PurchaseId = p.Id, Items = new List<ReceiveItem> { new() { PurchaseItemId = itemId, Quantity = 1 } } }, Guid.NewGuid()));
    }

    [Fact]
    public async Task Cancelled_Purchase_Cannot_Receive()
    {
        using var db = CreateDb();
        var supplier = new Supplier { SupplierName = "S", Phone = "0911", IsActive = true };
        db.Suppliers.Add(supplier);
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var svc = new PurchaseService(db);
        var p = await svc.CreateAsync(new CreatePurchaseRequest { SupplierId = supplier.Id, Items = new List<PurchaseItemRequest> { new() { ProductId = product.Id, Quantity = 5, UnitPrice = 10 } } }, Guid.NewGuid());
        await svc.CancelAsync(p.Id);
        var itemId = p.Items.First().Id!.Value;
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.ReceiveAsync(new ReceivePurchaseRequest { PurchaseId = p.Id, Items = new List<ReceiveItem> { new() { PurchaseItemId = itemId, Quantity = 1 } } }, Guid.NewGuid()));
    }
}