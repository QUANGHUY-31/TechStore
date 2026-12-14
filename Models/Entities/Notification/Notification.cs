namespace TechStoreWebApi.Models.Entities.Notification;

public sealed class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EventKey { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<NotificationRecipient> Recipients { get; set; } = new List<NotificationRecipient>();
}

// Each recipient row also acts as a durable outbox entry. SentAt means dispatched,
// not received/read: offline clients recover through the REST inbox.
public sealed class NotificationRecipient
{
    public Guid NotificationId { get; set; }
    public Notification Notification { get; set; } = null!;
    public Guid UserId { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime NextAttemptAt { get; set; } = DateTime.UtcNow;
    public int Attempts { get; set; }
}
