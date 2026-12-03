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

    public async Task EnqueueAsync(string eventType, string idempotencyKey, Guid recipientUserId, string title, string message, Guid? businessId = null, string? entityType = null, Guid? entityId = null)
    {
        var exists = await _db.OutboxMessages.AnyAsync(o => o.IdempotencyKey == idempotencyKey);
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
        await _db.SaveChangesAsync();
    }

    public async Task<int> ProcessPendingAsync(int batchSize = 50)
    {
        var now = DateTime.UtcNow;
        // recover stale Processing messages older than 5 minutes
        var stale = await _db.OutboxMessages.Where(o => o.Status == OutboxStatus.Processing && o.UpdatedAt < now.AddMinutes(-5)).ToListAsync();
        foreach (var s in stale) { s.Status = OutboxStatus.Pending; }

        var pending = await _db.OutboxMessages
            .Where(o => o.Status == OutboxStatus.Pending && (o.NextRetryAt == null || o.NextRetryAt <= now))
            .OrderBy(o => o.CreatedAt).Take(batchSize).ToListAsync();
        await _db.SaveChangesAsync();

        var processed = 0;
        foreach (var msg in pending)
        {
            try
            {
                msg.Status = OutboxStatus.Processing;
                await _db.SaveChangesAsync();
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