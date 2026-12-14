using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Chat;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class ChatRepository(AppDbContext db) : IChatRepository
{
    public async Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct)
    {
        // A Gemini call can span two transactions in this scope; never reuse an old tracked mode.
        db.ChangeTracker.Clear();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            var result = await action(ct);
            await transaction.CommitAsync(ct);
            return result;
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException ||
                                   ex.GetBaseException() is SqlException { Number: 1205 })
        {
            throw new ChatException(409, "Hội thoại vừa được cập nhật. Vui lòng tải lại và thử lại.");
        }
    }

    public Task<User?> GetUserAsync(Guid id, CancellationToken ct) =>
        db.Users.AsNoTracking().Include(user => user.UserRoles).ThenInclude(role => role.Role)
            .FirstOrDefaultAsync(user => user.Id == id, ct);

    public Task<Conversation?> GetAsync(Guid id, bool forUpdate, CancellationToken ct)
    {
        var source = forUpdate
            ? db.Conversations.FromSqlInterpolated(
                $"SELECT * FROM conversations WITH (UPDLOCK, HOLDLOCK) WHERE id = {id}")
            : db.Conversations.AsNoTracking().Where(item => item.Id == id);
        return source.Include(item => item.Customer).SingleOrDefaultAsync(ct);
    }

    public async Task<(IReadOnlyList<Conversation> Items, int Count)> ListAsync(
        Guid? customerId, PagedQuery query, CancellationToken ct)
    {
        var source = db.Conversations.AsNoTracking().AsQueryable();
        if (customerId.HasValue) source = source.Where(item => item.CustomerId == customerId);
        var count = await source.CountAsync(ct);
        var items = await source.Include(item => item.Customer)
            .OrderByDescending(item => item.UpdatedAt).ThenByDescending(item => item.Id)
            .Skip(Offset(query)).Take(query.PageSize).ToListAsync(ct);
        return (items, count);
    }

    public async Task<(IReadOnlyList<ChatMessage> Items, int Count)> MessagesAsync(
        Guid id, PagedQuery query, CancellationToken ct)
    {
        var source = db.ChatMessages.AsNoTracking().Where(item => item.ConversationId == id);
        var count = await source.CountAsync(ct);
        var items = await source.OrderByDescending(item => item.SentAt).ThenByDescending(item => item.Id)
            .Skip(Offset(query)).Take(query.PageSize).ToListAsync(ct);
        return (items, count);
    }

    private static int Offset(PagedQuery query) =>
        (int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue);

    public Task AddAsync(Conversation conversation, CancellationToken ct) => db.Conversations.AddAsync(conversation, ct).AsTask();
    public Task AddMessageAsync(ChatMessage message, CancellationToken ct) => db.ChatMessages.AddAsync(message, ct).AsTask();
    public async Task SaveAsync(CancellationToken ct) => await db.SaveChangesAsync(ct);

    public Task<bool> VariantExistsAsync(Guid id, CancellationToken ct) =>
        db.ProductVariants.AnyAsync(item => item.Id == id, ct);

    public async Task<IReadOnlyList<Guid>> PendingAsync(int count, CancellationToken ct) =>
        await db.Conversations.AsNoTracking()
            .Where(item => item.Mode == ChatMode.AI_AUTO && item.PendingAiMessageId != null)
            .OrderBy(item => item.UpdatedAt).Select(item => item.Id).Take(count).ToListAsync(ct);

    public async Task<IReadOnlyList<ChatMessage>> RecentMessagesAsync(Guid id, int count, CancellationToken ct) =>
        await db.ChatMessages.AsNoTracking().Where(item => item.ConversationId == id)
            .OrderByDescending(item => item.SentAt).ThenByDescending(item => item.Id).Take(count).ToListAsync(ct);

    public async Task<ChatProductContext?> ProductContextAsync(Guid id, CancellationToken ct)
    {
        var variant = await db.ProductVariants.AsNoTracking()
            .Include(item => item.Product).Include(item => item.Specifications).Include(item => item.Inventory)
            .SingleOrDefaultAsync(item => item.Id == id && item.Status == "ACTIVE" && item.Product.Status == "ACTIVE", ct);
        return variant is null ? null : new ChatProductContext(
            variant.Id, variant.Product.Name, variant.VariantName, variant.Sku, variant.Price,
            variant.Product.WarrantyMonths,
            variant.Inventory is null ? null : Math.Max(0, variant.Inventory.Available), DateTime.UtcNow,
            variant.Specifications.Select(item => new ChatSpecification(item.SpecName, item.SpecValue, item.Unit)).ToList());
    }

    public Task<Guid?> LastProductVariantIdAsync(Guid conversationId, CancellationToken ct) =>
        db.ChatMessages.AsNoTracking()
            .Where(item => item.ConversationId == conversationId && item.ProductVariantId != null && item.SenderRole == SenderRole.Customer)
            .OrderByDescending(item => item.SentAt).ThenByDescending(item => item.Id)
            .Select(item => item.ProductVariantId).FirstOrDefaultAsync(ct);
}
