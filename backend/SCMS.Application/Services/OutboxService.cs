using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;

namespace SCMS.Application.Services;

public class OutboxService : IOutboxService
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationService _notif;
    public OutboxService(IApplicationDbContext db, INotificationService notif) { _db = db; _notif = notif; }

    /// <summary>
    /// Adds an outbox message to the current unit of work. Does not call SaveChanges so the
    /// message commits (or rolls back) atomically with the business operation.
    /// </summary>
    public async Task EnqueueAsync(string eventType, string idempotencyKey, Guid recipientUserId, string title, string message, Guid? businessId = null, string? entityType = null, Guid? entityId = null)
    {
        var exists = await _db.OutboxMessages.AnyAsync(o => o.IdempotencyKey == idempotencyKey)
            || _db.OutboxMessages.Local.Any(o => o.IdempotencyKey == idempotencyKey);
        if (exists) return;
        var payload = JsonSerializer.Serialize(new { title, message, entityType, entityId });
        _db.OutboxMessages.Add(new OutboxMessage
        {
            EventType = eventType,
            IdempotencyKey = idempotencyKey,
            RecipientUserId = recipientUserId,
            BusinessProfileId = businessId,
            Payload = payload,
            Status = OutboxStatus.Pending
        });
        await Task.CompletedTask;
    }

    public async Task<int> ProcessPendingAsync(int batchSize = 50)
    {
        var now = DateTime.UtcNow;

        // Recover messages stuck in Processing after a worker crash.
        await _db.OutboxMessages
            .Where(o => o.Status == OutboxStatus.Processing && o.UpdatedAt < now.AddMinutes(-5))
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OutboxStatus.Pending)
                .SetProperty(o => o.NextRetryAt, (DateTime?)null));

        var candidates = await _db.OutboxMessages
            .Where(o => o.Status == OutboxStatus.Pending && (o.NextRetryAt == null || o.NextRetryAt <= now))
            .OrderBy(o => o.CreatedAt).Take(batchSize).ToListAsync();

        var processed = 0;
        foreach (var msg in candidates)
        {
            // Atomic claim: only the worker that flips Pending -> Processing owns the message.
            var claimed = await _db.OutboxMessages
                .Where(o => o.Id == msg.Id && o.Status == OutboxStatus.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OutboxStatus.Processing));
            if (claimed == 0) continue;

            try
            {
                var p = JsonSerializer.Deserialize<Payload>(msg.Payload) ?? new Payload();
                if (msg.RecipientUserId.HasValue)
                    await _notif.CreateAsync(msg.RecipientUserId.Value, p.title ?? msg.EventType, p.message ?? "", msg.EventType, msg.BusinessProfileId, p.entityType, p.entityId);
                msg.Status = OutboxStatus.Processed;
                msg.Error = null;
                processed++;
            }
            catch (Exception ex)
            {
                msg.RetryCount++;
                msg.Error = ex.GetType().Name;
                msg.Status = msg.RetryCount >= 5 ? OutboxStatus.Failed : OutboxStatus.Pending;
                msg.NextRetryAt = DateTime.UtcNow.AddSeconds(Math.Pow(2, Math.Min(msg.RetryCount, 8)));
            }
            await _db.SaveChangesAsync();
        }
        return processed;
    }

    private class Payload { public string? title { get; set; } public string? message { get; set; } public string? entityType { get; set; } public Guid? entityId { get; set; } }
}