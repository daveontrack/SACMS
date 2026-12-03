using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;

namespace SCMS.Application.Services;

public class AuditService : IAuditService
{
    private readonly IApplicationDbContext _db;
    public AuditService(IApplicationDbContext db) { _db = db; }
    public async Task LogAsync(Guid? userId, Guid? businessId, Guid? branchId, string action, string entityType, string? entityId, string? oldValues = null, string? newValues = null, string? ip = null, string? userAgent = null)
    {
        _db.AuditLogs.Add(new AuditLog { UserId = userId, Action = action, Entity = entityType, EntityId = entityId, OldValues = oldValues, NewValues = newValues, IpAddress = ip, Timestamp = DateTime.UtcNow });
        await _db.SaveChangesAsync();
    }
}