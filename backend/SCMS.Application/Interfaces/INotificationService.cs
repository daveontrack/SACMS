namespace SCMS.Application.Interfaces;

public interface INotificationService
{
    Task<List<NotificationDto>> GetAsync(Guid recipientUserId, int page, int pageSize, bool? unreadOnly = null);
    Task<int> UnreadCountAsync(Guid recipientUserId);
    Task MarkReadAsync(Guid id, Guid recipientUserId);
    Task MarkAllReadAsync(Guid recipientUserId);
    Task DeleteAsync(Guid id, Guid recipientUserId);
    Task CreateAsync(Guid recipientUserId, string title, string message, string type, Guid? businessId = null, string? entityType = null, Guid? entityId = null);
    Task CreateAnnouncementAsync(string title, string message, Guid? businessId = null);
}

public class NotificationDto { public Guid Id { get; set; } public string Title { get; set; } = string.Empty; public string Message { get; set; } = string.Empty; public string Type { get; set; } = string.Empty; public bool IsRead { get; set; } public DateTime CreatedAt { get; set; } }