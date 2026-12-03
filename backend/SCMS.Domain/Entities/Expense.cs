using SCMS.Domain.Common;
using SCMS.Domain.Enums;

namespace SCMS.Domain.Entities;

public class Expense : BaseEntity
{
    public string ExpenseNumber { get; set; } = string.Empty;
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public ExpenseCategory Category { get; set; } = ExpenseCategory.Other;
    public Guid? CategoryId { get; set; }
    public ExpenseCategoryEntity? CategoryRef { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; } = 0;
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Draft;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public string? PaymentReference { get; set; }
    public string? Payee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string? ReceiptUrl { get; set; }
    public string? Notes { get; set; }
    public Guid RecordedById { get; set; }
    public Guid? ApprovedById { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? RejectionReason { get; set; }
}