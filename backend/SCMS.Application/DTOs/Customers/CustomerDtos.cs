using SCMS.Domain.Enums;

namespace SCMS.Application.DTOs.Customers;

public class CustomerDto
{
    public Guid Id { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public string? CustomerCode { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? BusinessName { get; set; }
    public CustomerType CustomerType { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? AlternativePhone { get; set; }
    public string? Email { get; set; }
    public string? Tin { get; set; }
    public string? Region { get; set; }
    public string? Zone { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? City { get; set; }
    public string? SubCity { get; set; }
    public string? StreetAddress { get; set; }
    public string? Address { get; set; }
    public DateTime RegistrationDate { get; set; }
    public decimal CreditLimit { get; set; }
    public decimal OutstandingBalance { get; set; }
    public decimal AvailableCredit { get; set; }
    public bool IsActive { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class CustomerStatsDto
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Inactive { get; set; }
    public int NewThisMonth { get; set; }
    public int WithOutstanding { get; set; }
    public decimal TotalOutstanding { get; set; }
}

public class CustomerBalanceDto
{
    public Guid CustomerId { get; set; }
    public decimal CreditLimit { get; set; }
    public decimal OutstandingBalance { get; set; }
    public decimal AvailableCredit { get; set; }
}

public class CustomerTransactionDto
{
    public string Type { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class CustomerTransactionsDto
{
    public Guid CustomerId { get; set; }
    public List<CustomerTransactionDto> Items { get; set; } = new();
}

public class CreateCustomerRequest
{
    public Guid? BusinessProfileId { get; set; }
    public string? CustomerCode { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? BusinessName { get; set; }
    public CustomerType CustomerType { get; set; } = CustomerType.Individual;
    public string Phone { get; set; } = string.Empty;
    public string? AlternativePhone { get; set; }
    public string? Email { get; set; }
    public string? Tin { get; set; }
    public string? Region { get; set; }
    public string? Zone { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? City { get; set; }
    public string? SubCity { get; set; }
    public string? StreetAddress { get; set; }
    public string? Address { get; set; }
    public decimal CreditLimit { get; set; } = 0;
}

public class UpdateCustomerRequest : CreateCustomerRequest { }
