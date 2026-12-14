using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using TechStoreWebApi.Hubs;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Notification;
using TechStoreWebApi.Services.Implementations;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize(Roles = StaffAccess.WarehouseRoles)]
public sealed class NotificationsController(NotificationService service, IHubContext<NotificationHub> hub,
    ILogger<NotificationsController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationResponse>>> List(CancellationToken ct,
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] bool unreadOnly = false) =>
        Ok(await service.ListAsync(await service.RequireRecipientAsync(User, ct), pageNumber, pageSize, unreadOnly, ct));

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadNotificationCount>> Count(CancellationToken ct) =>
        Ok(new UnreadNotificationCount(await service.CountAsync(await service.RequireRecipientAsync(User, ct), ct)));

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        var userId = await service.RequireRecipientAsync(User, ct);
        if (!await service.ReadAsync(userId, id, ct))
            return Problem(statusCode: 404, title: "Không tìm thấy thông báo.");
        await NotifyReadChangedAsync(userId);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        var userId = await service.RequireRecipientAsync(User, ct);
        await service.ReadAllAsync(userId, ct);
        await NotifyReadChangedAsync(userId);
        return NoContent();
    }

    private async Task NotifyReadChangedAsync(Guid userId)
    {
        try { await hub.Clients.User(userId.ToString()).SendAsync("NotificationsChanged", new { reason = "READ_STATE_CHANGED" }); }
        catch (Exception ex) { logger.LogWarning(ex, "Notification read-state broadcast failed for {UserId}", userId); }
    }
}
