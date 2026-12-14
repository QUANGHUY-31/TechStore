using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TechStoreWebApi.Services.Implementations;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Hubs;

[Authorize(Roles = StaffAccess.WarehouseRoles)]
public sealed class NotificationHub(NotificationService service) : Hub
{
    public const string Route = "/hubs/notifications";
    public override async Task OnConnectedAsync()
    {
        await service.RequireRecipientAsync(Context.User, Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }
}
