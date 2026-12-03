using SCMS.Domain.Common;
using SCMS.Domain.Enums;

namespace SCMS.Domain.Entities;

public class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public Guid? ParentId { get; set; }
    public Category? Parent { get; set; }
    public ICollection<Category> Children { get; set; } = new List<Category>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
    public bool IsActive { get; set; } = true;
}

public class Brand : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public string? Barcode { get; set; }
    public string? Description { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    public Guid? BrandId { get; set; }
    public Brand? Brand { get; set; }
    public decimal PurchasePrice { get; set; } = 0;
    public decimal SellingPrice { get; set; } = 0;
    public UnitOfMeasure Unit { get; set; } = UnitOfMeasure.Piece;
    public bool IsTaxable { get; set; } = true;
    public decimal TaxRate { get; set; } = 0;
    public decimal? TaxOverrideRate { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public decimal InitialStock { get; set; } = 0;
    public decimal MinStock { get; set; } = 0;
    public decimal StockQuantity { get; set; } = 0;
    public string? ImageUrl { get; set; }
    public ProductStatus Status { get; set; } = ProductStatus.Active;
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    public ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();
    public ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();
    public ICollection<ReturnItem> ReturnItems { get; set; } = new List<ReturnItem>();
}
