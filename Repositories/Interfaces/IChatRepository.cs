using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Chat;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Repositories.Interfaces;

public interface IChatRepository
{
    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct);
    Task<User?> GetUserAsync(Guid id, CancellationToken ct);
    Task<Conversation?> GetAsync(Guid id, bool forUpdate, CancellationToken ct);
    Task<(IReadOnlyList<Conversation> Items, int Count)> ListAsync(Guid? customerId, PagedQuery query, CancellationToken ct);
    Task<(IReadOnlyList<ChatMessage> Items, int Count)> MessagesAsync(Guid id, PagedQuery query, CancellationToken ct);
    Task AddAsync(Conversation conversation, CancellationToken ct);
    Task AddMessageAsync(ChatMessage message, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task<bool> VariantExistsAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Guid>> PendingAsync(int count, CancellationToken ct);
    Task<IReadOnlyList<ChatMessage>> RecentMessagesAsync(Guid id, int count, CancellationToken ct);
    Task<ChatProductContext?> ProductContextAsync(Guid id, CancellationToken ct);
    Task<Guid?> LastProductVariantIdAsync(Guid conversationId, CancellationToken ct);
}
