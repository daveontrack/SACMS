using SCMS.Domain.Enums;

namespace SCMS.Application.DTOs.Payments;

public class PaymentDto
{
    public Guid Id { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public Guid? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public Guid? SaleId { get; set; }
    public Guid? PurchaseId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public TransactionType Type { get; set; }
    public DateTime PaymentDate { get; set; }
    public PaymentStatus Status { get; set; }
    public string? Notes { get; set; }
    public List<PaymentAllocationDto> Allocations { get; set; } = new();
}

public class PaymentAllocationDto
{
    public Guid PurchaseId { get; set; }
    public decimal Amount { get; set; }
}

public class CreatePaymentRequest
{
    public Guid? CustomerId { get; set; }
    public Guid? SupplierId { get; set; }
    public Guid? SaleId { get; set; }
    public Guid? PurchaseId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public TransactionType Type { get; set; } = TransactionType.CustomerPayment;
    public DateTime? PaymentDate { get; set; }
    public string? Notes { get; set; }
    public string? Reference { get; set; }
    public List<PaymentAllocationDto> Allocations { get; set; } = new();
}
