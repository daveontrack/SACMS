namespace SCMS.Application.DTOs.Business;

public class BusinessProfileDto
{
    public Guid Id { get; set; }
    public string LegalName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string BusinessType { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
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
}

public class UpsertBusinessProfileRequest
{
    public string LegalName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string BusinessType { get; set; } = "Other";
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
}

public class BusinessSettingsDto
{
    public string Currency { get; set; } = "ETB";
    public string CurrencySymbol { get; set; } = "ብር";
    public decimal TaxRate { get; set; } = 15m;
    public bool VatEnabled { get; set; } = true;
    public bool TaxInclusive { get; set; } = false;
    public string TaxLabel { get; set; } = "VAT";
    public string TimeZone { get; set; } = "Africa/Addis_Ababa";
    public string DefaultLanguage { get; set; } = "en";
}

public class UpdateBusinessSettingsRequest : BusinessSettingsDto { }

public class InvoiceSettingsDto
{
    public string InvoicePrefix { get; set; } = "INV";
    public string NumberingFormat { get; set; } = "{PREFIX}-{YYYY}-{0000}";
    public string? Footer { get; set; }
    public string? DefaultNotes { get; set; }
    public bool ShowTin { get; set; } = true;
    public bool ShowLogo { get; set; } = true;
}

public class UpdateInvoiceSettingsRequest : InvoiceSettingsDto { }
