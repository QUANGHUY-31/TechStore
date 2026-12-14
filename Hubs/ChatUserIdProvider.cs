using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace TechStoreWebApi.Hubs;

public sealed class ChatUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        Guid.TryParse(connection.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id.ToString() : null;
}
