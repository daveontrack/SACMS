using SCMS.Domain.Common;
using SCMS.Domain.Enums;

namespace SCMS.Domain.Entities;

public class Return : BaseEntity
{
    public string ReturnNumber { get; set; } = string.Empty;
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
    public Guid SaleId { get; set; }
    public Sale Sale { get; set; } = null!;
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;
    public string? Reason { get; set; }
    public ReturnStatus Status { get; set; } = ReturnStatus.Pending;
    public Guid? RequestedById { get; set; }
    public Guid? ApprovedById { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public decimal Subtotal { get; set; } = 0;
    public decimal TaxAmount { get; set; } = 0;
    public decimal TotalAmount { get; set; } = 0;
    public decimal RefundableAmount { get; set; } = 0;
    public decimal RefundedAmount { get; set; } = 0;
    public decimal RefundAmount { get; set; } = 0;
    public string? Notes { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public ICollection<ReturnItem> Items { get; set; } = new List<ReturnItem>();
}

public class ReturnItem : BaseEntity
{
    public Guid ReturnId { get; set; }
    public Return Return { get; set; } = null!;
    public Guid SaleItemId { get; set; }
    public SaleItem SaleItem { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string? ProductName { get; set; }
    public decimal Quantity { get; set; }
    public decimal QuantityApproved { get; set; } = 0;
    public decimal QuantityReceived { get; set; } = 0;
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; } = 0;
    public decimal AppliedTaxRate { get; set; } = 0;
    public decimal TaxableAmount { get; set; } = 0;
    public decimal TaxAmount { get; set; } = 0;
    public decimal Total { get; set; }
    public decimal RefundAmount { get; set; } = 0;
    public ReturnCondition Condition { get; set; } = ReturnCondition.Restockable;
    public RestockDecision RestockDecision { get; set; } = RestockDecision.PendingInspection;
}