using SCMS.Domain.Common;
using SCMS.Domain.Enums;

namespace SCMS.Domain.Entities;

public enum BusinessType
{
    SoleProprietorship = 0,
    Partnership = 1,
    PrivateLimitedCompany = 2,
    ShareCompany = 3,
    Cooperative = 4,
    Other = 5
}

public class BusinessProfile : BaseEntity
{
    public string LegalName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public BusinessType BusinessType { get; set; } = BusinessType.Other;
    public string? LogoPath { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? AlternativePhone { get; set; }
    public string? Website { get; set; }
    public string? Tin { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? Address { get; set; }
    public string? Region { get; set; }
    public string? Zone { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? StreetOrBuilding { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public BusinessStatus Status { get; set; } = BusinessStatus.Active;
}
