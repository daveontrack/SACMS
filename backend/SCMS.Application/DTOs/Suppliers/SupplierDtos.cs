using SCMS.Domain.Enums;

namespace SCMS.Application.DTOs.Suppliers;

public class SupplierDto
{
    public Guid Id { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public string? SupplierCode { get; set; }
    public SupplierType SupplierType { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? BusinessName { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? AlternativePhone { get; set; }
    public string? Email { get; set; }
    public string? Tin { get; set; }
    public string? Region { get; set; }
    public string? Zone { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? StreetAddress { get; set; }
    public string? Address { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Notes { get; set; }
    public decimal CreditLimit { get; set; }
    public decimal OutstandingBalance { get; set; }
    public decimal AvailableCredit { get; set; }
    public bool IsActive { get; set; }
}

public class CreateSupplierRequest
{
    public Guid? BusinessProfileId { get; set; }
    public string? SupplierCode { get; set; }
    public SupplierType SupplierType { get; set; } = SupplierType.Company;
    public string SupplierName { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? BusinessName { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? AlternativePhone { get; set; }
    public string? Email { get; set; }
    public string? Tin { get; set; }
    public string? Region { get; set; }
    public string? Zone { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? StreetAddress { get; set; }
    public string? Address { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Notes { get; set; }
    public decimal CreditLimit { get; set; } = 0;
}

public class UpdateSupplierRequest : CreateSupplierRequest { }

public class SupplierStatsDto
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Inactive { get; set; }
    public int NewThisMonth { get; set; }
    public int WithOutstanding { get; set; }
    public decimal TotalOutstanding { get; set; }
}

public class SupplierBalanceDto
{
    public Guid SupplierId { get; set; }
    public decimal CreditLimit { get; set; }
    public decimal OutstandingBalance { get; set; }
    public decimal AvailableCredit { get; set; }
}

public class SupplierTransactionDto
{
    public string Type { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class SupplierTransactionsDto
{
    public Guid SupplierId { get; set; }
    public List<SupplierTransactionDto> Items { get; set; } = new();
}
