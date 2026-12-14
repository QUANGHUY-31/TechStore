using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Chat;
using TechStoreWebApi.Hubs;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class SignalRChatNotifier(
    IHubContext<ChatHub> hub, AppDbContext db, ILogger<SignalRChatNotifier> logger) : IChatNotifier
{
    public async Task PublishAsync(ChatUpdate update, CancellationToken cancellationToken)
    {
        try
        {
            // Resolve recipients from current roles, avoiding stale membership on long-lived connections.
            var userIds = await db.Users.AsNoTracking()
                .Where(user => user.Status == UserStatus.Active && user.UserRoles.Any(
                    role => role.Role.Name == "OWNER" || role.Role.Name == "ADMIN" || role.Role.Name == "WAREHOUSE_STAFF"))
                .Select(user => user.Id).ToListAsync(cancellationToken);
            // Match the GUID format used by ChatUserIdProvider for case-sensitive SignalR IDs.
            var supportIds = userIds.Select(id => id.ToString()).ToList();
            var recipientIds = new HashSet<string>(supportIds);
            if (await db.Users.AnyAsync(user => user.Id == update.Conversation.CustomerId && user.Status == UserStatus.Active, cancellationToken))
                recipientIds.Add(update.Conversation.CustomerId.ToString());
            await hub.Clients.Users(recipientIds.ToList()).SendAsync("ChatUpdated", update, cancellationToken);
            if (update.SupportReason is not null)
                await hub.Clients.Users(supportIds).SendAsync("SupportRequested", update, cancellationToken);
        }
        catch (Exception ex)
        {
            // The message is already committed; a failed notification must not turn it into a failed send.
            logger.LogWarning(ex, "Chat notification failed for {ConversationId}; clients can reload history.", update.Conversation.Id);
        }
    }
}
