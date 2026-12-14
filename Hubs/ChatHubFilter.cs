using Microsoft.AspNetCore.SignalR;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Hubs;

public sealed class ChatHubFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try { return await next(invocationContext); }
        catch (ChatException ex) { throw new HubException($"{ex.StatusCode}: {ex.Message}"); }
    }
}
