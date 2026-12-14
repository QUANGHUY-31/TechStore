using TechStoreWebApi.DTOs.Chat;

namespace TechStoreWebApi.Services.Interfaces;

public interface IChatNotifier
{
    Task PublishAsync(ChatUpdate update, CancellationToken cancellationToken);
}
