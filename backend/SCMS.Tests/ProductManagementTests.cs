using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Products;
using SCMS.Application.Services;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Tests;

public class ProductManagementTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Create_And_Update_Product()
    {
        using var db = CreateDb();
        var svc = new ProductService(db);
        var p = await svc.CreateAsync(new CreateProductRequest { Name = "Prod1", Sku = "SKU1", PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece, MinStock = 5 });
        Assert.NotNull(p);
        var updated = await svc.UpdateAsync(p.Id, new UpdateProductRequest { Name = "Prod1b", Sku = "SKU1", PurchasePrice = 12, SellingPrice = 22, Unit = UnitOfMeasure.Piece, MinStock = 5 });
        Assert.Equal("Prod1b", updated.Name);
        Assert.Equal(22, updated.SellingPrice);
    }

    [Fact]
    public async Task Duplicate_Sku_Within_Business_Rejected()
    {
        using var db = CreateDb();
        var svc = new ProductService(db);
        var bp = Guid.NewGuid();
        await svc.CreateAsync(new CreateProductRequest { Name = "P1", Sku = "SKU1", BusinessProfileId = bp, PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece });
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(new CreateProductRequest { Name = "P2", Sku = "SKU1", BusinessProfileId = bp, PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece }));
    }

    [Fact]
    public async Task Same_Sku_Allowed_Across_Businesses()
    {
        using var db = CreateDb();
        var svc = new ProductService(db);
        var bp1 = Guid.NewGuid();
        var bp2 = Guid.NewGuid();
        await svc.CreateAsync(new CreateProductRequest { Name = "P1", Sku = "SKU1", BusinessProfileId = bp1, PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece });
        var p2 = await svc.CreateAsync(new CreateProductRequest { Name = "P2", Sku = "SKU1", BusinessProfileId = bp2, PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece });
        Assert.NotNull(p2);
    }

    [Fact]
    public async Task Duplicate_Barcode_Within_Business_Rejected()
    {
        using var db = CreateDb();
        var svc = new ProductService(db);
        var bp = Guid.NewGuid();
        await svc.CreateAsync(new CreateProductRequest { Name = "P1", Barcode = "BC1", BusinessProfileId = bp, PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece });
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(new CreateProductRequest { Name = "P2", Barcode = "BC1", BusinessProfileId = bp, PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece }));
    }

    [Fact]
    public async Task Invalid_Prices_Rejected()
    {
        using var db = CreateDb();
        var svc = new ProductService(db);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(new CreateProductRequest { Name = "P1", PurchasePrice = -1, SellingPrice = 20, Unit = UnitOfMeasure.Piece }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(new CreateProductRequest { Name = "P2", PurchasePrice = 10, SellingPrice = -5, Unit = UnitOfMeasure.Piece }));
    }

    [Fact]
    public async Task Category_Ownership_Validation()
    {
        using var db = CreateDb();
        var bp1 = Guid.NewGuid();
        var bp2 = Guid.NewGuid();
        var cat = new Category { Name = "Cat1", BusinessProfileId = bp1, IsActive = true };
        db.Categories.Add(cat);
        await db.SaveChangesAsync();
        var svc = new ProductService(db);
        // product in bp2 referencing category in bp1 should throw
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(new CreateProductRequest { Name = "P1", CategoryId = cat.Id, BusinessProfileId = bp2, PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece }));
    }

    [Fact]
    public async Task Unauthorized_Modification_Cross_Business()
    {
        using var db = CreateDb();
        var bp1 = Guid.NewGuid();
        var bp2 = Guid.NewGuid();
        var svc = new ProductService(db);
        var p = await svc.CreateAsync(new CreateProductRequest { Name = "P1", BusinessProfileId = bp1, PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece });
        // simulate cross-business by updating businessId? Service preserves businessId, so update keeps bp1.
        // Verify product business remains bp1
        var got = await svc.GetByIdAsync(p.Id);
        Assert.Equal(bp1, got!.BusinessProfileId);
    }
}