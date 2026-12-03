using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Sales;
using SCMS.Application.Services;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Tests;

public class SalesHardeningTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Checkout_Success_Deducts_Stock()
    {
        using var db = CreateDb();
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece, StockQuantity = 5, IsTaxable = false };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var svc = new SaleService(db);
        var sale = await svc.CheckoutAsync(new CreateSaleRequest { Items = new List<SaleItemRequest> { new() { ProductId = product.Id, Quantity = 2, UnitPrice = 20 } } }, Guid.NewGuid());
        Assert.Single(sale.Items);
        var p = await db.Products.FindAsync(product.Id);
        Assert.Equal(3, p!.StockQuantity);
    }

    [Fact]
    public async Task Insufficient_Stock_Throws()
    {
        using var db = CreateDb();
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece, StockQuantity = 1 };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var svc = new SaleService(db);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CheckoutAsync(new CreateSaleRequest { Items = new List<SaleItemRequest> { new() { ProductId = product.Id, Quantity = 5 } } }, Guid.NewGuid()));
    }

    [Fact]
    public async Task Tax_Inclusive_Calculation()
    {
        using var db = CreateDb();
        // business settings
        db.BusinessSettings.Add(new BusinessSetting { Key = "vat_enabled", Value = "true" });
        db.BusinessSettings.Add(new BusinessSetting { Key = "tax_rate", Value = "15" });
        db.BusinessSettings.Add(new BusinessSetting { Key = "tax_inclusive", Value = "true" });
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 115, Unit = UnitOfMeasure.Piece, StockQuantity = 5, IsTaxable = true };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var svc = new SaleService(db);
        var sale = await svc.CheckoutAsync(new CreateSaleRequest { Items = new List<SaleItemRequest> { new() { ProductId = product.Id, Quantity = 1 } } }, Guid.NewGuid());
        // tax = 115 - 115/1.15 = 15
        Assert.Equal(15m, sale.TaxAmount);
    }

    [Fact]
    public async Task Zero_Tax_Override()
    {
        using var db = CreateDb();
        db.BusinessSettings.Add(new BusinessSetting { Key = "vat_enabled", Value = "true" });
        db.BusinessSettings.Add(new BusinessSetting { Key = "tax_rate", Value = "15" });
        db.BusinessSettings.Add(new BusinessSetting { Key = "tax_inclusive", Value = "false" });
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 100, Unit = UnitOfMeasure.Piece, StockQuantity = 5, IsTaxable = true, TaxOverrideRate = 0 };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var svc = new SaleService(db);
        var sale = await svc.CheckoutAsync(new CreateSaleRequest { Items = new List<SaleItemRequest> { new() { ProductId = product.Id, Quantity = 1 } } }, Guid.NewGuid());
        Assert.Equal(0m, sale.TaxAmount);
    }

    [Fact]
    public async Task Discount_Unauthorized_Throws()
    {
        using var db = CreateDb();
        db.BusinessSettings.Add(new BusinessSetting { Key = "max_discount_percent", Value = "10" });
        var product = new Product { Name = "P", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 100, Unit = UnitOfMeasure.Piece, StockQuantity = 5 };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var svc = new SaleService(db);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => svc.CheckoutAsync(new CreateSaleRequest { Items = new List<SaleItemRequest> { new() { ProductId = product.Id, Quantity = 1 } }, DiscountType = 1, DiscountValue = 50 }, Guid.NewGuid(), null, false));
    }
}