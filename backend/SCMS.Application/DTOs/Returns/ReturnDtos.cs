using SCMS.Domain.Enums;

namespace SCMS.Application.DTOs.Returns;

public class ReturnItemRequest { public Guid SaleItemId { get; set; } public decimal Quantity { get; set; } public ReturnCondition Condition { get; set; } = ReturnCondition.Restockable; }

public class CreateReturnRequest { public Guid SaleId { get; set; } public string? Reason { get; set; } public List<ReturnItemRequest> Items { get; set; } = new(); public decimal RefundAmount { get; set; } }

public class ReceiveReturnItem { public Guid ReturnItemId { get; set; } public decimal Quantity { get; set; } public ReturnCondition Condition { get; set; } public RestockDecision RestockDecision { get; set; } }

public class CreateRefundRequest { public decimal Amount { get; set; } public PaymentMethod Method { get; set; } public string? Reference { get; set; } public string? Notes { get; set; } }

public class ReturnItemDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Quantity { get; set; }
    public decimal QuantityApproved { get; set; }
    public decimal QuantityReceived { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal AppliedTaxRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
    public decimal RefundAmount { get; set; }
    public ReturnCondition Condition { get; set; }
    public RestockDecision RestockDecision { get; set; }
}

public class ReturnDto
{
    public Guid Id { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public Guid SaleId { get; set; }
    public string? InvoiceNumber { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public DateTime ReturnDate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal RefundableAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public string? Reason { get; set; }
    public ReturnStatus Status { get; set; }
    public List<ReturnItemDto> Items { get; set; } = new();
}

public class EligibleItemDto
{
    public Guid SaleItemId { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal OriginalQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal EligibleQuantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class ReturnEligibilityDto
{
    public Guid SaleId { get; set; }
    public string? InvoiceNumber { get; set; }
    public List<EligibleItemDto> Items { get; set; } = new();
}