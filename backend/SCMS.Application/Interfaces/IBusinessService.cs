using SCMS.Application.DTOs.Business;

namespace SCMS.Application.Interfaces;

public interface IBusinessService
{
    Task<BusinessProfileDto?> GetProfileAsync();
    Task<BusinessProfileDto> UpsertProfileAsync(UpsertBusinessProfileRequest r);
    Task<string> UploadLogoAsync(Stream stream, string fileName, string contentType, long length);
    Task<BusinessSettingsDto> GetSettingsAsync(Guid? businessId = null);
    Task<BusinessSettingsDto> UpdateSettingsAsync(UpdateBusinessSettingsRequest r, Guid? businessId = null);
    Task<InvoiceSettingsDto> GetInvoiceSettingsAsync();
    Task<InvoiceSettingsDto> UpdateInvoiceSettingsAsync(UpdateInvoiceSettingsRequest r);
}
