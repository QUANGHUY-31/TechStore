using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class ChatAiWorker(IServiceScopeFactory scopeFactory, ILogger<ChatAiWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var ids = await scope.ServiceProvider.GetRequiredService<IChatRepository>().PendingAsync(4, stoppingToken);
                await Task.WhenAll(ids.Select(id => ProcessOneAsync(id, stoppingToken)));
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Chat AI worker failed; pending work remains in SQL Server.");
                try { await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            }
        }
    }

    private async Task ProcessOneAsync(Guid id, CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ChatAiProcessor>().ProcessAsync(id, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { logger.LogError(ex, "AI processing failed for conversation {ConversationId}.", id); }
    }
}
