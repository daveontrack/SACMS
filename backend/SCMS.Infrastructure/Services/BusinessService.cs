using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Identity;
using SCMS.Application.DTOs.Business;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Infrastructure.Identity;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Identity;

namespace SCMS.Infrastructure.Services;

public class BusinessService : IBusinessService
{
    private readonly IApplicationDbContext _db;
    private readonly IHostEnvironment _env;
    private readonly UserManager<ApplicationUser> _users;
    private const long MaxLogoBytes = 2 * 1024 * 1024;

    public BusinessService(IApplicationDbContext db, IHostEnvironment env, UserManager<ApplicationUser> users)
    {
        _db = db; _env = env; _users = users;
    }

    private static BusinessType ParseType(string s) => Enum.TryParse<BusinessType>(s, true, out var t) ? t : BusinessType.Other;

    public async Task<BusinessProfileDto?> GetProfileAsync(Guid? businessId = null)
    {
        var q = _db.BusinessProfiles.AsQueryable();
        if (businessId.HasValue) q = q.Where(x => x.Id == businessId.Value);
        var p = await q.FirstOrDefaultAsync();
        return p == null ? null : Map(p);
    }

    public async Task<BusinessProfileDto> UpsertProfileAsync(UpsertBusinessProfileRequest r, Guid? businessId = null)
    {
        var p = businessId.HasValue
            ? await _db.BusinessProfiles.FirstOrDefaultAsync(x => x.Id == businessId.Value)
            : await _db.BusinessProfiles.FirstOrDefaultAsync();
        if (p == null)
        {
            p = new BusinessProfile();
            _db.BusinessProfiles.Add(p);
        }
        p.LegalName = r.LegalName;
        p.DisplayName = r.DisplayName;
        p.BusinessType = ParseType(r.BusinessType);
        p.Email = r.Email;
        p.Phone = r.Phone;
        p.AlternativePhone = r.AlternativePhone;
        p.Website = r.Website;
        p.Tin = r.Tin;
        p.RegistrationNumber = r.RegistrationNumber;
        p.Address = r.Address;
        p.Region = r.Region;
        p.Zone = r.Zone;
        p.Woreda = r.Woreda;
        p.Kebele = r.Kebele;
        p.StreetOrBuilding = r.StreetOrBuilding;
        p.Description = r.Description;
        p.IsActive = r.IsActive;
        p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Map(p);
    }

    public async Task<string> UploadLogoAsync(Stream stream, string fileName, string contentType, long length)
    {
        if (stream == null || length == 0) throw new InvalidOperationException("No file");
        if (length > MaxLogoBytes) throw new InvalidOperationException("File too large (max 2MB)");
        var allowed = new[] { "image/png", "image/jpeg", "image/webp" };
        if (!allowed.Contains(contentType.ToLowerInvariant())) throw new InvalidOperationException("Invalid file type");
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp")) throw new InvalidOperationException("Invalid extension");

        var dir = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads", "business");
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid()}{ext}";
        var path = Path.Combine(dir, name);
        using (var fs = File.Create(path)) await stream.CopyToAsync(fs);

        var p = await _db.BusinessProfiles.FirstOrDefaultAsync();
        if (p == null) { p = new BusinessProfile { LegalName = "Business", DisplayName = "Business" }; _db.BusinessProfiles.Add(p); }
        p.LogoPath = $"/uploads/business/{name}";
        p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return p.LogoPath;
    }

    public async Task<BusinessSettingsDto> GetSettingsAsync(Guid? businessId = null)
    {
        var get = async (string key, string def) =>
        {
            var q = _db.BusinessSettings.Where(x => x.Key == key);
            if (businessId.HasValue) q = q.Where(x => x.BusinessProfileId == businessId.Value);
            var s = await q.FirstOrDefaultAsync();
            return s?.Value ?? def;
        };
        return new BusinessSettingsDto
        {
            Currency = await get("currency", "ETB"),
            CurrencySymbol = await get("currency_symbol", "ብር"),
            TaxRate = decimal.TryParse(await get("tax_rate", "15"), out var tr) ? tr : 15m,
            VatEnabled = (await get("vat_enabled", "true")).ToLower() == "true",
            TaxInclusive = (await get("tax_inclusive", "false")).ToLower() == "true",
            TaxLabel = await get("tax_label", "VAT"),
            TimeZone = await get("timezone", "Africa/Addis_Ababa"),
            DefaultLanguage = await get("default_language", "en"),
        };
    }

    public async Task<BusinessSettingsDto> UpdateSettingsAsync(UpdateBusinessSettingsRequest r, Guid? businessId = null)
    {
        var upsert = async (string key, string value, string group) =>
        {
            var q = _db.BusinessSettings.Where(x => x.Key == key);
            if (businessId.HasValue) q = q.Where(x => x.BusinessProfileId == businessId.Value);
            var s = await q.FirstOrDefaultAsync();
            if (s == null) { s = new BusinessSetting { Key = key, Value = value, Group = group, BusinessProfileId = businessId }; _db.BusinessSettings.Add(s); }
            else { s.Value = value; s.UpdatedAt = DateTime.UtcNow; }
        };
        await upsert("currency", r.Currency, "Currency");
        await upsert("currency_symbol", r.CurrencySymbol, "Currency");
        await upsert("tax_rate", r.TaxRate.ToString(), "Tax");
        await upsert("vat_enabled", r.VatEnabled.ToString().ToLower(), "Tax");
        await upsert("tax_inclusive", r.TaxInclusive.ToString().ToLower(), "Tax");
        await upsert("tax_label", r.TaxLabel, "Tax");
        await upsert("timezone", r.TimeZone, "Regional");
        await upsert("default_language", r.DefaultLanguage, "Regional");
        await _db.SaveChangesAsync();
        return r;
    }

    public async Task<InvoiceSettingsDto> GetInvoiceSettingsAsync()
    {
        var get = async (string key, string def) =>
        {
            var s = await _db.BusinessSettings.FirstOrDefaultAsync(x => x.Key == key);
            return s?.Value ?? def;
        };
        return new InvoiceSettingsDto
        {
            InvoicePrefix = await get("invoice_prefix", "INV"),
            NumberingFormat = await get("invoice_numbering_format", "{PREFIX}-{YYYY}-{0000}"),
            Footer = await get("invoice_footer", string.Empty),
            DefaultNotes = await get("invoice_default_notes", string.Empty),
            ShowTin = (await get("invoice_show_tin", "true")).ToLower() == "true",
            ShowLogo = (await get("invoice_show_logo", "true")).ToLower() == "true",
        };
    }

    public async Task<InvoiceSettingsDto> UpdateInvoiceSettingsAsync(UpdateInvoiceSettingsRequest r)
    {
        var upsert = async (string key, string value, string group) =>
        {
            var s = await _db.BusinessSettings.FirstOrDefaultAsync(x => x.Key == key);
            if (s == null) { s = new BusinessSetting { Key = key, Value = value, Group = group }; _db.BusinessSettings.Add(s); }
            else { s.Value = value; s.UpdatedAt = DateTime.UtcNow; }
        };
        await upsert("invoice_prefix", r.InvoicePrefix, "Invoice");
        await upsert("invoice_numbering_format", r.NumberingFormat, "Invoice");
        await upsert("invoice_footer", r.Footer ?? string.Empty, "Invoice");
        await upsert("invoice_default_notes", r.DefaultNotes ?? string.Empty, "Invoice");
        await upsert("invoice_show_tin", r.ShowTin.ToString().ToLower(), "Invoice");
        await upsert("invoice_show_logo", r.ShowLogo.ToString().ToLower(), "Invoice");
        await _db.SaveChangesAsync();
        return r;
    }

    private static BusinessProfileDto Map(BusinessProfile p) => new()
    {
        Id = p.Id,
        LegalName = p.LegalName,
        DisplayName = p.DisplayName,
        BusinessType = p.BusinessType.ToString(),
        LogoUrl = p.LogoPath,
        Email = p.Email,
        Phone = p.Phone,
        AlternativePhone = p.AlternativePhone,
        Website = p.Website,
        Tin = p.Tin,
        RegistrationNumber = p.RegistrationNumber,
        Address = p.Address,
        Region = p.Region,
        Zone = p.Zone,
        Woreda = p.Woreda,
        Kebele = p.Kebele,
        StreetOrBuilding = p.StreetOrBuilding,
        Description = p.Description,
        IsActive = p.IsActive,
    };
}
