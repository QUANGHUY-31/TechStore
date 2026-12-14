namespace TechStoreWebApi.DTOs.Notification;

public sealed record NotificationResponse(Guid Id, string Type, string Title, string Body,
    string EntityType, Guid EntityId, DateTime CreatedAt, DateTime? ReadAt);
public sealed record UnreadNotificationCount(int UnreadCount);
