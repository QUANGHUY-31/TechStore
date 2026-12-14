using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Notification;
using TechStoreWebApi.Models.Entities.Notification;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class NotificationService(AppDbContext db) : INotificationWriter
{
    public async Task<Guid> RequireRecipientAsync(ClaimsPrincipal? principal, CancellationToken ct)
    {
        if (principal?.Identity?.IsAuthenticated != true || principal.FindFirstValue("token_type") is not null ||
            !Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            throw new ChatException(401, "Cần đăng nhập bằng access token hợp lệ.");
        if (!await db.Users.AnyAsync(u => u.Id == id && u.Status == UserStatus.Active &&
            u.UserRoles.Any(r => r.Role.Name == "ADMIN" || r.Role.Name == "OWNER" || r.Role.Name == "WAREHOUSE_STAFF"), ct))
            throw new ChatException(403, "Bạn không có quyền xem thông báo quản trị.");
        return id;
    }

    internal IQueryable<NotificationRecipient> Inbox(Guid userId) =>
        db.NotificationRecipients.Where(row => row.UserId == userId &&
            db.Users.Any(u => u.Id == userId && u.Status == UserStatus.Active && u.UserRoles.Any(r =>
                r.Role.Name == "ADMIN" || r.Role.Name == "OWNER" ||
                (r.Role.Name == "WAREHOUSE_STAFF" && row.Notification.Type == "CHAT_SUPPORT_REQUESTED"))));

    public async Task EnqueueAsync(string eventKey, string type, string title, string body,
        string entityType, Guid entityId, CancellationToken ct)
    {
        if (db.Notifications.Local.Any(n => n.EventKey == eventKey) ||
            await db.Notifications.AnyAsync(n => n.EventKey == eventKey, ct)) return;
        var ids = await db.Users.Where(u => u.Status == UserStatus.Active &&
            u.UserRoles.Any(r => r.Role.Name == "ADMIN" || r.Role.Name == "OWNER" ||
                (r.Role.Name == "WAREHOUSE_STAFF" && type == "CHAT_SUPPORT_REQUESTED")))
            .Select(u => u.Id).ToListAsync(ct);
        var now = DateTime.UtcNow;
        db.Notifications.Add(new Notification
        {
            EventKey = eventKey, Type = type, Title = title, Body = body,
            EntityType = entityType, EntityId = entityId, CreatedAt = now,
            Recipients = ids.Select(id => new NotificationRecipient { UserId = id, NextAttemptAt = now }).ToList()
        });
    }

    public async Task<PagedResult<NotificationResponse>> ListAsync(Guid userId, int pageNumber, int pageSize,
        bool unreadOnly, CancellationToken ct)
    {
        if (pageNumber < 1 || pageSize is < 1 or > 100 || (long)(pageNumber - 1) * pageSize > int.MaxValue)
            throw new ChatException(400, "Phân trang không hợp lệ; pageSize từ 1 đến 100.");
        var query = Inbox(userId).AsNoTracking();
        if (unreadOnly) query = query.Where(r => r.ReadAt == null);
        var count = await query.CountAsync(ct);
        var rows = await query.Include(r => r.Notification)
            .OrderByDescending(r => r.Notification.CreatedAt).ThenByDescending(r => r.NotificationId)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(rows.Select(ToResponse).ToList(), pageNumber, pageSize, count,
            (int)Math.Ceiling(count / (double)pageSize));
    }

    public Task<int> CountAsync(Guid userId, CancellationToken ct) =>
        Inbox(userId).CountAsync(r => r.ReadAt == null, ct);

    public async Task<bool> ReadAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var source = Inbox(userId).Where(r => r.NotificationId == id);
        if (!await source.AnyAsync(ct)) return false;
        await source.Where(r => r.ReadAt == null).ExecuteUpdateAsync(
            s => s.SetProperty(r => r.ReadAt, (DateTime?)DateTime.UtcNow), ct);
        return true;
    }

    public Task<int> ReadAllAsync(Guid userId, CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow;
        return Inbox(userId).Where(r => r.ReadAt == null &&
            r.Notification.CreatedAt <= cutoff).ExecuteUpdateAsync(s => s.SetProperty(r => r.ReadAt, (DateTime?)cutoff), ct);
    }

    public static NotificationResponse ToResponse(NotificationRecipient r) => new(
        r.NotificationId, r.Notification.Type, r.Notification.Title, r.Notification.Body,
        r.Notification.EntityType, r.Notification.EntityId,
        DateTime.SpecifyKind(r.Notification.CreatedAt, DateTimeKind.Utc),
        r.ReadAt is { } read ? DateTime.SpecifyKind(read, DateTimeKind.Utc) : null);
}
