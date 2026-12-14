using TechStoreWebApi.DTOs.Chat;
using TechStoreWebApi.Models.Entities.Chat;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations;

public sealed class ChatAiProcessor(IChatRepository repository, IChatAiProvider provider, IChatNotifier notifier)
{
    private sealed record Work(long Revision, Guid MessageId, Guid? ProductVariantId, ChatAiContext Context);

    public async Task ProcessAsync(Guid conversationId, CancellationToken ct)
    {
        var work = await repository.InTransactionAsync<Work?>(async token =>
        {
            var conversation = await repository.GetAsync(conversationId, true, token);
            if (conversation?.Mode != ChatMode.AI_AUTO || conversation.PendingAiMessageId is not Guid pendingId)
                return null;
            var messages = await repository.RecentMessagesAsync(conversationId, 20, token);
            if (!messages.Any(message => message.Id == pendingId && message.SenderRole == SenderRole.Customer))
                return null;
            var variantId = await repository.LastProductVariantIdAsync(conversationId, token);
            var product = variantId.HasValue ? await repository.ProductContextAsync(variantId.Value, token) : null;
            var history = messages.Reverse().Select(message => new ChatAiTurn(
                message.SenderRole.ToString(), message.Content, message.AttachmentUrl is not null)).ToList();
            return new Work(conversation.Revision, pendingId, variantId, new ChatAiContext(history, product));
        }, ct);
        if (work is null) return;

        // External HTTP call runs outside the SQL transaction and outside the customer's hub invocation.
        var result = await provider.GenerateAsync(work.Context, ct);

        var update = await repository.InTransactionAsync<ChatUpdate?>(async token =>
        {
            var conversation = await repository.GetAsync(conversationId, true, token);
            if (conversation is null || !ChatStateMachine.CanApplyAi(conversation, work.Revision, work.MessageId))
                return null;

            // If stock or price changed while Gemini was thinking, regenerate against fresh facts on the next poll.
            if (result.Action == ChatAiResult.ReplyAction && work.Context.Product is { } before)
            {
                var current = await repository.ProductContextAsync(before.Id, token);
                if (current is null || current.Price != before.Price || current.AvailableStock != before.AvailableStock)
                    return null;
            }

            conversation.PendingAiMessageId = null;
            string? supportReason = null;
            ChatMessage message;
            if (result.Action == ChatAiResult.HandoffAction)
            {
                ChatStateMachine.RequestHuman(conversation);
                supportReason = "AI_OUT_OF_SCOPE";
                message = new ChatMessage
                {
                    ConversationId = conversationId, SenderRole = SenderRole.System,
                    Content = "Yêu cầu của bạn đã được chuyển đến tư vấn viên. Vui lòng chờ phản hồi."
                };
            }
            else if (result.Action == ChatAiResult.ReplyAction)
            {
                message = new ChatMessage
                {
                    ConversationId = conversationId, SenderRole = SenderRole.AI,
                    Content = result.Reply, ProductVariantId = work.ProductVariantId
                };
            }
            else
            {
                // Provider failures are not a new state transition. A customer can retry or request a human.
                message = new ChatMessage
                {
                    ConversationId = conversationId, SenderRole = SenderRole.System,
                    Content = "AI tạm thời chưa thể trả lời. Bạn có thể gửi lại câu hỏi hoặc bấm Gặp tư vấn viên."
                };
            }
            ChatStateMachine.AddMessage(conversation, message);
            await repository.AddMessageAsync(message, token);
            await repository.SaveAsync(token);
            return new ChatUpdate(ChatStateMachine.ToResponse(conversation), ChatStateMachine.ToResponse(message), supportReason);
        }, ct);
        if (update is not null) await notifier.PublishAsync(update, CancellationToken.None);
    }
}
