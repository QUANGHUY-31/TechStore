using Microsoft.AspNetCore.Authentication.JwtBearer;
using TechStoreWebApi.Hubs;

namespace TechStoreWebApi.Helpers;

public static class ChatJwtEvents
{
    public static Task ReadAccessToken(MessageReceivedContext context)
    {
        // Query tokens are accepted only on the authenticated SignalR endpoints.
        if ((context.Request.Path.StartsWithSegments(ChatHub.Route) ||
             context.Request.Path.StartsWithSegments(NotificationHub.Route)) &&
            !context.Request.Headers.ContainsKey("Authorization") &&
            context.Request.Query.TryGetValue("access_token", out var token) && token.Count == 1)
            context.Token = token[0];
        return Task.CompletedTask;
    }
}
