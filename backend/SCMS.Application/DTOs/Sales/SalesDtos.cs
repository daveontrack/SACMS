using SCMS.Domain.Enums;

namespace SCMS.Application.DTOs.Sales;

public class SaleItemDto { public Guid ProductId { get; set; } public string? ProductName { get; set; } public string? ProductSku { get; set; } public decimal Quantity { get; set; } public decimal UnitPrice { get; set; } public decimal Discount { get; set; } public decimal AppliedTaxRate { get; set; } public decimal TaxableAmount { get; set; } public decimal TaxAmount { get; set; } public bool TaxInclusive { get; set; } public decimal Total { get; set; } }

public class SaleDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public Guid? BranchId { get; set; }
    public Guid SalespersonId { get; set; }
    public DateTime SaleDate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public SaleStatus Status { get; set; }
    public string? Notes { get; set; }
    public List<SaleItemDto> Items { get; set; } = new();
}

public class SaleItemRequest { public Guid ProductId { get; set; } public decimal Quantity { get; set; } public decimal? UnitPrice { get; set; } public decimal Discount { get; set; } = 0; }

public class CreateSaleRequest
{
    public Guid? CustomerId { get; set; }
    public Guid? BranchId { get; set; }
    public List<SaleItemRequest> Items { get; set; } = new();
    public decimal DiscountAmount { get; set; } = 0;
    public int DiscountType { get; set; } = 0; // 0=fixed,1=percent
    public decimal DiscountValue { get; set; } = 0;
    public decimal TaxRate { get; set; } = 0; // global tax rate %
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public decimal PaidAmount { get; set; } = 0;
    public string? Notes { get; set; }
    public bool IsCredit { get; set; } = false;
}

public class PosCheckoutRequest : CreateSaleRequest { }
