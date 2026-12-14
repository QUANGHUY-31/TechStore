using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.Hubs;

namespace TechStoreWebApi.Services.Implementations;

public sealed class NotificationWorker(IServiceScopeFactory scopes, ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await DispatchBatchAsync(ct);
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Notification worker failed; deliveries remain in the database.");
                try { await Task.Delay(TimeSpan.FromSeconds(15), ct); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            }
        }
    }

    public async Task DispatchBatchAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<NotificationService>();
        var hub = scope.ServiceProvider.GetRequiredService<IHubContext<NotificationHub>>();
        var now = DateTime.UtcNow;
        // Only committed recipient rows are visible to this separate scope/connection.
        var pending = await db.NotificationRecipients.AsNoTracking().Include(r => r.Notification)
            .Where(r => r.SentAt == null && r.NextAttemptAt <= now)
            .OrderBy(r => r.NextAttemptAt).ThenBy(r => r.NotificationId).Take(50).ToListAsync(ct);
        foreach (var row in pending)
        {
            var source = db.NotificationRecipients.Where(r => r.NotificationId == row.NotificationId &&
                r.UserId == row.UserId && r.SentAt == null);
            try
            {
                if (await service.Inbox(row.UserId).AnyAsync(r => r.NotificationId == row.NotificationId, ct))
                    await hub.Clients.User(row.UserId.ToString()).SendAsync("NotificationCreated",
                        NotificationService.ToResponse(row), ct);
                // Updating only delivery fields preserves concurrent read operations.
                await source.ExecuteUpdateAsync(s => s.SetProperty(r => r.SentAt, (DateTime?)DateTime.UtcNow), ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Notification dispatch failed for {NotificationId}", row.NotificationId);
                var next = DateTime.UtcNow.AddSeconds(Math.Min(300, Math.Pow(2, Math.Min(row.Attempts + 1, 8))));
                await source.ExecuteUpdateAsync(s => s.SetProperty(r => r.Attempts, r => r.Attempts + 1)
                    .SetProperty(r => r.NextAttemptAt, next), ct);
            }
        }
    }
}
