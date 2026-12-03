using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Products;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;

namespace SCMS.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly IApplicationDbContext _db;
    public CategoryService(IApplicationDbContext db) { _db = db; }
    public async Task<List<CategoryDto>> GetAllAsync(Guid? businessId = null)
    {
        var q = _db.Categories.Where(c => !c.IsDeleted);
        if (businessId.HasValue) q = q.Where(c => c.BusinessProfileId == businessId.Value);
        return await q.OrderBy(c => c.Name).Select(c => new CategoryDto { Id = c.Id, Name = c.Name, Description = c.Description, ParentId = c.ParentId, BusinessProfileId = c.BusinessProfileId, IsActive = c.IsActive }).ToListAsync();
    }
    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest r)
    {
        if (!string.IsNullOrWhiteSpace(r.Name))
        {
            var dup = await _db.Categories.AnyAsync(c => !c.IsDeleted && c.Name == r.Name && c.BusinessProfileId == r.BusinessProfileId);
            if (dup) throw new InvalidOperationException("Category name already exists in this business");
        }
        var c = new Category { Name = r.Name, Description = r.Description, ParentId = r.ParentId, BusinessProfileId = r.BusinessProfileId };
        _db.Categories.Add(c); await _db.SaveChangesAsync();
        return new CategoryDto { Id = c.Id, Name = c.Name, Description = c.Description, ParentId = c.ParentId, BusinessProfileId = c.BusinessProfileId, IsActive = c.IsActive };
    }
    public async Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest r)
    {
        var c = await _db.Categories.FindAsync(id) ?? throw new KeyNotFoundException();
        c.Name = r.Name; c.Description = r.Description; c.ParentId = r.ParentId; c.UpdatedAt = DateTime.UtcNow;
        // Preserve business ownership; do not allow changing via update
        await _db.SaveChangesAsync();
        return new CategoryDto { Id = c.Id, Name = c.Name, Description = c.Description, ParentId = c.ParentId, IsActive = c.IsActive };
    }
    public async Task SetStatusAsync(Guid id, bool isActive)
    {
        var c = await _db.Categories.FindAsync(id) ?? throw new KeyNotFoundException();
        c.IsActive = isActive; c.UpdatedAt = DateTime.UtcNow; await _db.SaveChangesAsync();
    }
    public async Task DeleteAsync(Guid id)
    {
        var c = await _db.Categories.FindAsync(id) ?? throw new KeyNotFoundException();
        var inUse = await _db.Products.AnyAsync(p => !p.IsDeleted && p.CategoryId == id);
        if (inUse) throw new InvalidOperationException("Cannot delete category with products");
        c.IsDeleted = true; c.UpdatedAt = DateTime.UtcNow; await _db.SaveChangesAsync();
    }
}

public class BrandService : IBrandService
{
    private readonly IApplicationDbContext _db;
    public BrandService(IApplicationDbContext db) { _db = db; }
    public async Task<List<BrandDto>> GetAllAsync(Guid? businessId = null)
    {
        var q = _db.Brands.Where(b => !b.IsDeleted);
        if (businessId.HasValue) q = q.Where(b => b.BusinessProfileId == businessId.Value);
        return await q.OrderBy(b => b.Name).Select(b => new BrandDto { Id = b.Id, Name = b.Name, Description = b.Description, BusinessProfileId = b.BusinessProfileId, IsActive = b.IsActive }).ToListAsync();
    }
    public async Task<BrandDto> CreateAsync(CreateBrandRequest r)
    {
        if (!string.IsNullOrWhiteSpace(r.Name))
        {
            var dup = await _db.Brands.AnyAsync(b => !b.IsDeleted && b.Name == r.Name && b.BusinessProfileId == r.BusinessProfileId);
            if (dup) throw new InvalidOperationException("Brand name already exists in this business");
        }
        var b = new Brand { Name = r.Name, Description = r.Description, BusinessProfileId = r.BusinessProfileId };
        _db.Brands.Add(b); await _db.SaveChangesAsync();
        return new BrandDto { Id = b.Id, Name = b.Name, Description = b.Description, BusinessProfileId = b.BusinessProfileId, IsActive = b.IsActive };
    }
    public async Task<BrandDto> UpdateAsync(Guid id, UpdateBrandRequest r)
    {
        var b = await _db.Brands.FindAsync(id) ?? throw new KeyNotFoundException();
        b.Name = r.Name; b.Description = r.Description; b.UpdatedAt = DateTime.UtcNow;
        // Preserve business ownership; do not allow changing via update
        await _db.SaveChangesAsync();
        return new BrandDto { Id = b.Id, Name = b.Name, Description = b.Description, IsActive = b.IsActive };
    }
    public async Task SetStatusAsync(Guid id, bool isActive)
    {
        var b = await _db.Brands.FindAsync(id) ?? throw new KeyNotFoundException();
        b.IsActive = isActive; b.UpdatedAt = DateTime.UtcNow; await _db.SaveChangesAsync();
    }
    public async Task DeleteAsync(Guid id)
    {
        var b = await _db.Brands.FindAsync(id) ?? throw new KeyNotFoundException();
        var inUse = await _db.Products.AnyAsync(p => !p.IsDeleted && p.BrandId == id);
        if (inUse) throw new InvalidOperationException("Cannot delete brand with products");
        b.IsDeleted = true; b.UpdatedAt = DateTime.UtcNow; await _db.SaveChangesAsync();
    }
}

public class ProductService : IProductService
{
    private readonly IApplicationDbContext _db;
    public ProductService(IApplicationDbContext db) { _db = db; }

    private IQueryable<Product> BaseQuery() => _db.Products.Where(p => !p.IsDeleted).Include(p => p.Category).Include(p => p.Brand);

    public async Task<PagedResult<ProductDto>> GetPagedAsync(PagedQuery query, Guid? categoryId = null, Guid? businessId = null)
    {
        var q = BaseQuery();
        if (categoryId.HasValue) q = q.Where(p => p.CategoryId == categoryId);
        if (businessId.HasValue) q = q.Where(p => p.BusinessProfileId == businessId.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.ToLower();
            q = q.Where(p => p.Name.ToLower().Contains(s) || (p.Sku != null && p.Sku.ToLower().Contains(s)) || (p.Barcode != null && p.Barcode.Contains(s)));
        }
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var items = await q.OrderBy(p => p.Name).Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<ProductDto> { Items = items.Select(Map).ToList(), TotalCount = total, Page = page, PageSize = size };
    }

    public async Task<ProductDto?> GetByIdAsync(Guid id)
    {
        var p = await BaseQuery().FirstOrDefaultAsync(x => x.Id == id);
        return p == null ? null : Map(p);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest r)
    {
        // Validate category/brand belong to same business
        if (r.CategoryId.HasValue)
        {
            var cat = await _db.Categories.FindAsync(r.CategoryId.Value);
            if (cat != null && r.BusinessProfileId.HasValue && cat.BusinessProfileId.HasValue && cat.BusinessProfileId.Value != r.BusinessProfileId.Value)
                throw new InvalidOperationException("Category does not belong to this business");
        }
        if (r.BrandId.HasValue)
        {
            var brand = await _db.Brands.FindAsync(r.BrandId.Value);
            if (brand != null && r.BusinessProfileId.HasValue && brand.BusinessProfileId.HasValue && brand.BusinessProfileId.Value != r.BusinessProfileId.Value)
                throw new InvalidOperationException("Brand does not belong to this business");
        }
        if (r.PurchasePrice < 0 || r.SellingPrice < 0) throw new InvalidOperationException("Prices must be nonnegative");
        if (!string.IsNullOrWhiteSpace(r.Sku))
        {
            var dupSku = await _db.Products.AnyAsync(p => !p.IsDeleted && p.Sku == r.Sku && p.BusinessProfileId == r.BusinessProfileId);
            if (dupSku) throw new InvalidOperationException("SKU already exists in this business");
        }
        if (!string.IsNullOrWhiteSpace(r.Barcode))
        {
            var dupBc = await _db.Products.AnyAsync(p => !p.IsDeleted && p.Barcode == r.Barcode && p.BusinessProfileId == r.BusinessProfileId);
            if (dupBc) throw new InvalidOperationException("Barcode already exists in this business");
        }
        var p = new Product
        {
            Name = r.Name, Sku = r.Sku, Barcode = r.Barcode, Description = r.Description,
            CategoryId = r.CategoryId, BrandId = r.BrandId, BusinessProfileId = r.BusinessProfileId, BranchId = r.BranchId, PurchasePrice = r.PurchasePrice,
            SellingPrice = r.SellingPrice, Unit = r.Unit, IsTaxable = r.IsTaxable, TaxRate = r.TaxRate, TaxOverrideRate = r.TaxOverrideRate,
            InitialStock = r.InitialStock, MinStock = r.MinStock, StockQuantity = r.InitialStock, ImageUrl = r.ImageUrl
        };
        _db.Products.Add(p);
        if (r.InitialStock > 0)
        {
            _db.InventoryTransactions.Add(new InventoryTransaction { ProductId = p.Id, Type = Domain.Enums.InventoryTransactionType.StockIn, Quantity = r.InitialStock, BalanceAfter = r.InitialStock, Notes = "Initial stock" });
        }
        await _db.SaveChangesAsync();
        return Map(p);
    }

    public async Task<ProductDto> UpdateAsync(Guid id, UpdateProductRequest r)
    {
        var p = await _db.Products.FindAsync(id) ?? throw new KeyNotFoundException();
        if (r.PurchasePrice < 0 || r.SellingPrice < 0) throw new InvalidOperationException("Prices must be nonnegative");
        var existing = await _db.Products.FindAsync(id);
        if (existing != null && !string.IsNullOrWhiteSpace(r.Sku) && r.Sku != existing.Sku)
        {
            var dupSku = await _db.Products.AnyAsync(p => p.Id != id && !p.IsDeleted && p.Sku == r.Sku && p.BusinessProfileId == existing.BusinessProfileId);
            if (dupSku) throw new InvalidOperationException("SKU already exists in this business");
        }
        if (existing != null && !string.IsNullOrWhiteSpace(r.Barcode) && r.Barcode != existing.Barcode)
        {
            var dupBc = await _db.Products.AnyAsync(p => p.Id != id && !p.IsDeleted && p.Barcode == r.Barcode && p.BusinessProfileId == existing.BusinessProfileId);
            if (dupBc) throw new InvalidOperationException("Barcode already exists in this business");
        }
        p.Name = r.Name; p.Sku = r.Sku; p.Barcode = r.Barcode; p.Description = r.Description;
        p.CategoryId = r.CategoryId; p.BrandId = r.BrandId; p.BusinessProfileId = existing?.BusinessProfileId ?? r.BusinessProfileId; p.BranchId = r.BranchId; p.PurchasePrice = r.PurchasePrice;
        p.SellingPrice = r.SellingPrice; p.Unit = r.Unit; p.IsTaxable = r.IsTaxable; p.TaxRate = r.TaxRate; p.TaxOverrideRate = r.TaxOverrideRate;
        p.MinStock = r.MinStock; p.ImageUrl = r.ImageUrl; p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(id))!;
    }

    public async Task SetStatusAsync(Guid id, bool isActive)
    {
        var p = await _db.Products.FindAsync(id) ?? throw new KeyNotFoundException();
        p.Status = isActive ? Domain.Enums.ProductStatus.Active : Domain.Enums.ProductStatus.Inactive;
        p.UpdatedAt = DateTime.UtcNow; await _db.SaveChangesAsync();
    }
    public async Task DeleteAsync(Guid id)
    {
        var p = await _db.Products.FindAsync(id) ?? throw new KeyNotFoundException();
        p.IsDeleted = true; p.Status = Domain.Enums.ProductStatus.Inactive; p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<List<ProductDto>> SearchAsync(string term, Guid? businessId = null)
    {
        var s = term.ToLower();
        var q = BaseQuery();
        if (businessId.HasValue) q = q.Where(p => p.BusinessProfileId == businessId.Value);
        var items = await q.Where(p => p.Name.ToLower().Contains(s) || (p.Sku != null && p.Sku.ToLower().Contains(s)) || (p.Barcode != null && p.Barcode.Contains(s))).Take(30).ToListAsync();
        return items.Select(Map).ToList();
    }

    public async Task<List<ProductDto>> GetLowStockAsync(Guid? businessId = null)
    {
        var q = BaseQuery();
        if (businessId.HasValue) q = q.Where(p => p.BusinessProfileId == businessId.Value);
        var items = await q.Where(p => p.StockQuantity <= p.MinStock).ToListAsync();
        return items.Select(Map).ToList();
    }

    public async Task<ProductStatsDto> GetStatisticsAsync(Guid? businessId = null)
    {
        var q = _db.Products.Where(p => !p.IsDeleted);
        if (businessId.HasValue) q = q.Where(p => p.BusinessProfileId == businessId.Value);
        var total = await q.CountAsync();
        var active = await q.CountAsync(p => p.Status == Domain.Enums.ProductStatus.Active);
        var lowStock = await q.CountAsync(p => p.StockQuantity <= p.MinStock);
        var value = await q.SumAsync(p => (decimal?)(p.StockQuantity * p.SellingPrice)) ?? 0;
        return new ProductStatsDto { TotalProducts = total, ActiveProducts = active, LowStockCount = lowStock, TotalValue = value };
    }

    private static ProductDto Map(Product p) => new()
    {
        Id = p.Id, Name = p.Name, Sku = p.Sku, Barcode = p.Barcode, Description = p.Description,
        CategoryId = p.CategoryId, CategoryName = p.Category?.Name, BrandId = p.BrandId, BrandName = p.Brand?.Name,
        BranchId = p.BranchId, BusinessProfileId = p.BusinessProfileId,
        PurchasePrice = p.PurchasePrice, SellingPrice = p.SellingPrice, Unit = p.Unit.ToString(),
        IsTaxable = p.IsTaxable, TaxRate = p.TaxRate, TaxOverrideRate = p.TaxOverrideRate, StockQuantity = p.StockQuantity, MinStock = p.MinStock,
        ImageUrl = p.ImageUrl, Status = p.Status.ToString()
    };
}
