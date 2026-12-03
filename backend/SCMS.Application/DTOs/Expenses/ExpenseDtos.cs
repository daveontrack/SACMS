using SCMS.Domain.Enums;

namespace SCMS.Application.DTOs.Expenses;

public class ExpenseDto
{
    public Guid Id { get; set; }
    public string ExpenseNumber { get; set; } = string.Empty;
    public Guid? BusinessProfileId { get; set; }
    public string? Title { get; set; }
    public ExpenseCategory Category { get; set; }
    public Guid? CategoryId { get; set; }
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal OutstandingAmount { get { return Amount - PaidAmount; } }
    public DateTime ExpenseDate { get; set; }
    public ExpenseStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? PaymentReference { get; set; }
    public string? Payee { get; set; }
    public Guid? BranchId { get; set; }
    public string? ReceiptUrl { get; set; }
    public string? Notes { get; set; }
    public Guid RecordedById { get; set; }
    public Guid? ApprovedById { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? RejectionReason { get; set; }
}

public class CreateExpenseRequest
{
    public string? Title { get; set; }
    public ExpenseCategory Category { get; set; } = ExpenseCategory.Other;
    public Guid? CategoryId { get; set; }
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public DateTime? ExpenseDate { get; set; }
    public Guid? BranchId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public string? PaymentReference { get; set; }
    public string? Payee { get; set; }
    public string? ReceiptUrl { get; set; }
    public string? Notes { get; set; }
}

public class UpdateExpenseRequest : CreateExpenseRequest { }

public class PayExpenseRequest
{
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public string? Reference { get; set; }
    public string? Notes { get; set; }
}

public class ExpenseCategoryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public bool IsActive { get; set; }
}

public class CreateExpenseCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateExpenseCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}