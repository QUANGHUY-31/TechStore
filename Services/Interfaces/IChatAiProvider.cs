using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Interfaces;

public interface IChatAiProvider
{
    Task<ChatAiResult> GenerateAsync(ChatAiContext context, CancellationToken cancellationToken);
}
