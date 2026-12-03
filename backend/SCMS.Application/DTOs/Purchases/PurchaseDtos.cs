using SCMS.Domain.Enums;

namespace SCMS.Application.DTOs.Purchases;

public class PurchaseItemDto { public Guid? Id { get; set; } public Guid ProductId { get; set; } public string? ProductName { get; set; } public string? ProductSku { get; set; } public decimal Quantity { get; set; } public decimal ReceivedQuantity { get; set; } public decimal UnitPrice { get; set; } public decimal Discount { get; set; } public decimal AppliedTaxRate { get; set; } public decimal TaxableAmount { get; set; } public decimal TaxAmount { get; set; } public decimal Total { get; set; } }

public class PurchaseDto
{
    public Guid Id { get; set; }
    public string PurchaseNumber { get; set; } = string.Empty;
    public Guid? BusinessProfileId { get; set; }
    public Guid SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public Guid? BranchId { get; set; }
    public PurchaseStatus Status { get; set; }
    public DateTime PurchaseDate { get; set; }
    public DateTime? ExpectedDeliveryDate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string? Notes { get; set; }
    public List<PurchaseItemDto> Items { get; set; } = new();
}

public class CreatePurchaseRequest
{
    public Guid SupplierId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public DateTime? ExpectedDeliveryDate { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? Notes { get; set; }
    public List<PurchaseItemRequest> Items { get; set; } = new();
}

public class PurchaseItemRequest { public Guid ProductId { get; set; } public decimal Quantity { get; set; } public decimal UnitPrice { get; set; } public decimal Discount { get; set; } }

public class ReceivePurchaseRequest { public Guid PurchaseId { get; set; } public List<ReceiveItem> Items { get; set; } = new(); }
public class ReceiveItem { public Guid PurchaseItemId { get; set; } public decimal Quantity { get; set; } }
