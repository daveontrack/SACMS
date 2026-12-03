using SCMS.Domain.Enums;

namespace SCMS.Application.DTOs.Products;

public class CategoryDto { public Guid Id { get; set; } public string Name { get; set; } = string.Empty; public string? Description { get; set; } public Guid? ParentId { get; set; } public Guid? BusinessProfileId { get; set; } public bool IsActive { get; set; } }
public class CreateCategoryRequest { public string Name { get; set; } = string.Empty; public string? Description { get; set; } public Guid? ParentId { get; set; } public Guid? BusinessProfileId { get; set; } }
public class UpdateCategoryRequest : CreateCategoryRequest { }

public class BrandDto { public Guid Id { get; set; } public string Name { get; set; } = string.Empty; public string? Description { get; set; } public Guid? BusinessProfileId { get; set; } public bool IsActive { get; set; } }
public class CreateBrandRequest { public string Name { get; set; } = string.Empty; public string? Description { get; set; } public Guid? BusinessProfileId { get; set; } }
public class UpdateBrandRequest : CreateBrandRequest { }

public class ProductStatsDto { public int TotalProducts { get; set; } public int ActiveProducts { get; set; } public int LowStockCount { get; set; } public decimal TotalValue { get; set; } }

public class ProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public string? Barcode { get; set; }
    public string? Description { get; set; }
    public Guid? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public Guid? BrandId { get; set; }
    public Guid? BranchId { get; set; }
    public string? BrandName { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public string Unit { get; set; } = string.Empty;
    public bool IsTaxable { get; set; }
    public decimal TaxRate { get; set; }
    public decimal? TaxOverrideRate { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal MinStock { get; set; }
    public string? ImageUrl { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public string? Barcode { get; set; }
    public string? Description { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? BrandId { get; set; }
    public Guid? BranchId { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public UnitOfMeasure Unit { get; set; } = UnitOfMeasure.Piece;
    public bool IsTaxable { get; set; } = true;
    public decimal TaxRate { get; set; } = 0;
    public decimal? TaxOverrideRate { get; set; }
    public decimal InitialStock { get; set; } = 0;
    public decimal MinStock { get; set; } = 0;
    public string? ImageUrl { get; set; }
    public Guid? BusinessProfileId { get; set; }
}

public class UpdateProductRequest : CreateProductRequest { }
