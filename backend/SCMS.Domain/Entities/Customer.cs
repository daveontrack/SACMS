using SCMS.Domain.Common;
using SCMS.Domain.Enums;

namespace SCMS.Domain.Entities;

public class Customer : BaseEntity
{
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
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
    public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;
    public decimal CreditLimit { get; set; } = 0;
    public decimal OutstandingBalance { get; set; } = 0;
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;
    public bool IsActive { get; set; } = true;
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public class Supplier : BaseEntity
{
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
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
    public decimal OutstandingBalance { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public class Branch : BaseEntity
{
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? Phone { get; set; }
    public string? AlternativePhone { get; set; }
    public string? Email { get; set; }
    public string? Region { get; set; }
    public string? Zone { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? StreetAddress { get; set; }
    public string? Address { get; set; }
    public bool IsMainBranch { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public BranchStatus Status { get; set; } = BranchStatus.Active;
    public ICollection<BranchUser> BranchUsers { get; set; } = new List<BranchUser>();
}

public class BranchUser : BaseEntity
{
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public Guid UserId { get; set; }
}
