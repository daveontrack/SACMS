using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Settings;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;

namespace SCMS.Application.Services;

public class SettingsService : ISettingsService
{
    private readonly IApplicationDbContext _db;
    public SettingsService(IApplicationDbContext db) { _db = db; }

    public async Task<List<SettingDto>> GetAllAsync() => await _db.BusinessSettings.Select(s => new SettingDto { Id = s.Id, Key = s.Key, Value = s.Value, Group = s.Group, Description = s.Description }).ToListAsync();

    public async Task<SettingDto?> GetByKeyAsync(string key)
    {
        var s = await _db.BusinessSettings.FirstOrDefaultAsync(x => x.Key == key);
        return s == null ? null : new SettingDto { Id = s.Id, Key = s.Key, Value = s.Value, Group = s.Group, Description = s.Description };
    }

    public async Task<SettingDto> UpsertAsync(CreateSettingRequest r)
    {
        var s = await _db.BusinessSettings.FirstOrDefaultAsync(x => x.Key == r.Key);
        if (s == null)
        {
            s = new BusinessSetting { Key = r.Key, Value = r.Value, Group = r.Group, Description = r.Description };
            _db.BusinessSettings.Add(s);
        }
        else
        {
            s.Value = r.Value; s.Group = r.Group; s.Description = r.Description; s.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        return new SettingDto { Id = s.Id, Key = s.Key, Value = s.Value, Group = s.Group, Description = s.Description };
    }

    public async Task DeleteAsync(Guid id)
    {
        var s = await _db.BusinessSettings.FindAsync(id) ?? throw new KeyNotFoundException();
        s.IsDeleted = true; s.UpdatedAt = DateTime.UtcNow; await _db.SaveChangesAsync();
    }
}
