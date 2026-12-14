using TechStoreWebApi.DTOs.Chat;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Chat;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations;

public sealed class ChatService(IChatRepository repository, IChatNotifier notifier, INotificationWriter notifications) : IChatService
{
    public Task ValidateActorAsync(ChatActor actor, CancellationToken ct) => GetValidatedActorNameAsync(actor, ct);

    private async Task<string> GetValidatedActorNameAsync(ChatActor actor, CancellationToken ct)
    {
        var user = await repository.GetUserAsync(actor.UserId, ct);
        if (user is null || user.Status != UserStatus.Active)
            throw new ChatException(403, "Tài khoản không hoạt động.");
        var roles = user.UserRoles.Select(item => item.Role.Name).ToHashSet(StringComparer.Ordinal);
        if (actor.IsSupport ? !roles.Overlaps(["OWNER", "ADMIN", "WAREHOUSE_STAFF"]) : !roles.Contains("CUSTOMER"))
            throw new ChatException(403, "Quyền chat đã thay đổi. Vui lòng đăng nhập lại.");
        return user.FullName;
    }

    public async Task<ConversationResponse> CreateAsync(ChatActor actor, CancellationToken ct)
    {
        var customerName = await GetValidatedActorNameAsync(actor, ct);
        if (actor.IsSupport) throw new ChatException(403, "Chỉ khách hàng tạo hội thoại mới.");
        var conversation = new Conversation { CustomerId = actor.UserId };
        await repository.AddAsync(conversation, ct);
        await repository.SaveAsync(ct);
        var response = ChatStateMachine.ToResponse(conversation, customerName);
        await notifier.PublishAsync(new ChatUpdate(response), CancellationToken.None);
        return response;
    }

    public async Task<ConversationResponse> GetAsync(Guid id, ChatActor actor, CancellationToken ct)
    {
        await ValidateActorAsync(actor, ct);
        return ChatStateMachine.ToResponse(await RequireConversationAsync(id, actor, false, ct));
    }

    public async Task<PagedResult<ConversationResponse>> ListAsync(ChatActor actor, PagedQuery query, CancellationToken ct)
    {
        ValidatePage(query);
        await ValidateActorAsync(actor, ct);
        var result = await repository.ListAsync(actor.IsSupport ? null : actor.UserId, query, ct);
        return Page(result.Items.Select(ChatStateMachine.ToResponse).ToList(), result.Count, query);
    }

    public async Task<PagedResult<ChatMessageResponse>> GetMessagesAsync(Guid id, ChatActor actor, PagedQuery query, CancellationToken ct)
    {
        ValidatePage(query);
        await GetAsync(id, actor, ct);
        var result = await repository.MessagesAsync(id, query, ct);
        return Page(result.Items.Select(ChatStateMachine.ToResponse).ToList(), result.Count, query);
    }

    public async Task<ChatUpdate> SendAsync(Guid id, ChatActor actor, SendChatMessageRequest request, CancellationToken ct)
    {
        if (request is null) throw new ChatException(400, "Thiếu nội dung tin nhắn.");
        var content = request.Content?.Trim() ?? string.Empty;
        var attachment = string.IsNullOrWhiteSpace(request.AttachmentUrl) ? null : request.AttachmentUrl.Trim();
        if ((content.Length == 0 && attachment is null) || content.Length > 8000)
            throw new ChatException(400, "Tin nhắn cần nội dung hoặc ảnh; nội dung tối đa 8000 ký tự.");
        if (attachment is not null && (attachment.Length > 1000 ||
            !Uri.TryCreate(attachment, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(url.Host, "res.cloudinary.com", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrEmpty(url.UserInfo)))
            throw new ChatException(400, "Ảnh đính kèm phải là URL HTTPS từ Cloudinary.");

        return await MutateAsync(id, actor, async (conversation, token) =>
        {
            if (request.ProductVariantId.HasValue && !await repository.VariantExistsAsync(request.ProductVariantId.Value, token))
                throw new ChatException(400, "Biến thể sản phẩm không tồn tại.");
            var message = new ChatMessage
            {
                ConversationId = id, SenderId = actor.UserId,
                SenderRole = actor.IsSupport ? SenderRole.Admin : SenderRole.Customer,
                Content = content, AttachmentUrl = attachment, ProductVariantId = request.ProductVariantId
            };
            ChatStateMachine.AddMessage(conversation, message);
            await repository.AddMessageAsync(message, token);
            return new ChatUpdate(ChatStateMachine.ToResponse(conversation), ChatStateMachine.ToResponse(message));
        }, ct);
    }

    public Task<ChatUpdate> RequestHumanAsync(Guid id, ChatActor actor, CancellationToken ct) =>
        RequestHumanCoreAsync(id, actor, "CUSTOMER_REQUEST", ct);

    public Task<ChatUpdate> BeginHumanSupportAsync(Guid id, ChatActor actor, CancellationToken ct)
    {
        RequireSupport(actor);
        return RequestHumanCoreAsync(id, actor, "ADMIN_INTERVENTION", ct);
    }

    private Task<ChatUpdate> RequestHumanCoreAsync(Guid id, ChatActor actor, string reason, CancellationToken ct) =>
        MutateAsync(id, actor, (conversation, _) =>
        {
            var changed = ChatStateMachine.RequestHuman(conversation);
            return Task.FromResult(new ChatUpdate(ChatStateMachine.ToResponse(conversation), SupportReason: changed ? reason : null));
        }, ct);

    public Task<ChatUpdate> EndHumanSupportAsync(Guid id, ChatActor actor, CancellationToken ct)
    {
        RequireSupport(actor);
        return MutateAsync(id, actor, (conversation, _) =>
        {
            ChatStateMachine.EndHumanSupport(conversation);
            return Task.FromResult(new ChatUpdate(ChatStateMachine.ToResponse(conversation)));
        }, ct);
    }

    public Task<ChatUpdate> MarkReadAsync(Guid id, ChatActor actor, CancellationToken ct)
    {
        RequireSupport(actor);
        return MutateAsync(id, actor, (conversation, _) =>
        {
            if (!conversation.IsReadByAdmin)
            {
                conversation.IsReadByAdmin = true;
                ChatStateMachine.Touch(conversation);
            }
            return Task.FromResult(new ChatUpdate(ChatStateMachine.ToResponse(conversation)));
        }, ct);
    }

    private async Task<ChatUpdate> MutateAsync(Guid id, ChatActor actor,
        Func<Conversation, CancellationToken, Task<ChatUpdate>> action, CancellationToken ct)
    {
        await ValidateActorAsync(actor, ct);
        var result = await repository.InTransactionAsync(async token =>
        {
            var conversation = await RequireConversationAsync(id, actor, true, token);
            var update = await action(conversation, token);
            if (update.SupportReason == "CUSTOMER_REQUEST" && !actor.IsSupport)
                await notifications.EnqueueAsync($"chat-support:{id}:{conversation.Revision}", "CHAT_SUPPORT_REQUESTED",
                    "Khách yêu cầu tư vấn viên", "Có khách hàng đang chờ hỗ trợ trực tiếp.", "Conversation", id, token);
            await repository.SaveAsync(token);
            return update;
        }, ct);
        // Notify only committed changes. Disconnecting the caller must not cancel delivery to the other party.
        await notifier.PublishAsync(result, CancellationToken.None);
        return result;
    }

    private async Task<Conversation> RequireConversationAsync(Guid id, ChatActor actor, bool forUpdate, CancellationToken ct)
    {
        var conversation = await repository.GetAsync(id, forUpdate, ct);
        if (conversation is null || (!actor.IsSupport && conversation.CustomerId != actor.UserId))
            throw new ChatException(404, "Không tìm thấy hội thoại.");
        return conversation;
    }

    private static void RequireSupport(ChatActor actor)
    {
        if (!actor.IsSupport) throw new ChatException(403, "Chỉ nhân viên hỗ trợ được thực hiện thao tác này.");
    }

    private static void ValidatePage(PagedQuery query)
    {
        if (query is null || query.PageNumber < 1 || query.PageSize is < 1 or > 100)
            throw new ChatException(400, "PageNumber phải >= 1 và PageSize từ 1 đến 100.");
    }

    private static PagedResult<T> Page<T>(IReadOnlyList<T> items, int count, PagedQuery query) =>
        new(items, query.PageNumber, query.PageSize, count, (int)Math.Ceiling(count / (double)query.PageSize));
}
