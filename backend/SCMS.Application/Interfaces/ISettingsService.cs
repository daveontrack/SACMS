using SCMS.Application.DTOs.Settings;

namespace SCMS.Application.Interfaces;

public interface ISettingsService
{
    Task<List<SettingDto>> GetAllAsync();
    Task<SettingDto?> GetByKeyAsync(string key);
    Task<SettingDto> UpsertAsync(CreateSettingRequest r);
    Task DeleteAsync(Guid id);
}
