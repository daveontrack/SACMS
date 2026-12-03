using SCMS.Domain.Common;

namespace SCMS.Domain.Entities;

public enum OutboxStatus { Pending, Processing, Processed, Failed }

public class OutboxMessage : BaseEntity
{
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public Guid? BusinessProfileId { get; set; }
    public Guid? RecipientUserId { get; set; }
    public OutboxStatus Status { get; set; } = OutboxStatus.Pending;
    public int RetryCount { get; set; } = 0;
    public DateTime? NextRetryAt { get; set; }
    public string? Error { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
}