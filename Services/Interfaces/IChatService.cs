using TechStoreWebApi.DTOs.Chat;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Interfaces;

public interface IChatService
{
    Task<ConversationResponse> CreateAsync(ChatActor actor, CancellationToken ct);
    Task<ConversationResponse> GetAsync(Guid id, ChatActor actor, CancellationToken ct);
    Task<PagedResult<ConversationResponse>> ListAsync(ChatActor actor, PagedQuery query, CancellationToken ct);
    Task<PagedResult<ChatMessageResponse>> GetMessagesAsync(Guid id, ChatActor actor, PagedQuery query, CancellationToken ct);
    Task<ChatUpdate> SendAsync(Guid id, ChatActor actor, SendChatMessageRequest request, CancellationToken ct);
    Task<ChatUpdate> RequestHumanAsync(Guid id, ChatActor actor, CancellationToken ct);
    Task<ChatUpdate> BeginHumanSupportAsync(Guid id, ChatActor actor, CancellationToken ct);
    Task<ChatUpdate> EndHumanSupportAsync(Guid id, ChatActor actor, CancellationToken ct);
    Task<ChatUpdate> MarkReadAsync(Guid id, ChatActor actor, CancellationToken ct);
    Task ValidateActorAsync(ChatActor actor, CancellationToken ct);
}
