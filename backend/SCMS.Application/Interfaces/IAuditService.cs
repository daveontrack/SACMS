namespace SCMS.Application.Interfaces;

public interface IAuditService
{
    Task LogAsync(Guid? userId, Guid? businessId, Guid? branchId, string action, string entityType, string? entityId, string? oldValues = null, string? newValues = null, string? ip = null, string? userAgent = null);
}