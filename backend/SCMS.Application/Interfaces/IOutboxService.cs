namespace SCMS.Application.Interfaces;

public interface IOutboxService
{
    Task EnqueueAsync(string eventType, string idempotencyKey, Guid recipientUserId, string title, string message, Guid? businessId = null, string? entityType = null, Guid? entityId = null);
    Task<int> ProcessPendingAsync(int batchSize = 50);
}