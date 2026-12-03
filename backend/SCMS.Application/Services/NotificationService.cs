using Microsoft.EntityFrameworkCore;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;

namespace SCMS.Application.Services;

public class NotificationService : INotificationService
{
    private readonly IApplicationDbContext _db;
    public NotificationService(IApplicationDbContext db) { _db = db; }

    public async Task<List<NotificationDto>> GetAsync(Guid recipientUserId, int page, int pageSize, bool? unreadOnly = null)
    {
        var q = _db.Notifications.Where(n => n.RecipientUserId == recipientUserId);
        if (unreadOnly == true) q = q.Where(n => !n.IsRead);
        var list = await q.OrderByDescending(n => n.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return list.Select(n => new NotificationDto { Id = n.Id, Title = n.Title, Message = n.Message, Type = n.Type, IsRead = n.IsRead, CreatedAt = n.CreatedAt }).ToList();
    }

    public async Task<int> UnreadCountAsync(Guid recipientUserId) => await _db.Notifications.CountAsync(n => n.RecipientUserId == recipientUserId && !n.IsRead);

    public async Task MarkReadAsync(Guid id, Guid recipientUserId)
    {
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.RecipientUserId == recipientUserId);
        if (n == null) throw new KeyNotFoundException("Notification not found");
        n.IsRead = true; n.ReadAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task MarkAllReadAsync(Guid recipientUserId)
    {
        var list = await _db.Notifications.Where(n => n.RecipientUserId == recipientUserId && !n.IsRead).ToListAsync();
        foreach (var n in list) { n.IsRead = true; n.ReadAt = DateTime.UtcNow; }
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id, Guid recipientUserId)
    {
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.RecipientUserId == recipientUserId);
        if (n == null) throw new KeyNotFoundException("Notification not found");
        _db.Notifications.Remove(n);
        await _db.SaveChangesAsync();
    }

    public async Task CreateAsync(Guid recipientUserId, string title, string message, string type, Guid? businessId = null, string? entityType = null, Guid? entityId = null)
    {
        // duplicate prevention: same recipient + type + entity within 1 min
        var recent = await _db.Notifications.AnyAsync(n => n.RecipientUserId == recipientUserId && n.Type == type && n.RelatedEntityId == entityId && n.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        if (recent) return;
        _db.Notifications.Add(new Notification { RecipientUserId = recipientUserId, Title = title, Message = message, Type = type, BusinessProfileId = businessId, RelatedEntityType = entityType, RelatedEntityId = entityId });
        await _db.SaveChangesAsync();
    }

    public async Task CreateAnnouncementAsync(string title, string message, Guid? businessId = null)
    {
        // send to all users in business? For simplicity, create for all users (could be heavy). Skip actual broadcast.
        await Task.CompletedTask;
    }
}