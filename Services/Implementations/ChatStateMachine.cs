using TechStoreWebApi.DTOs.Chat;
using TechStoreWebApi.Models.Entities.Chat;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Services.Implementations;

public static class ChatStateMachine
{
    public static bool RequestHuman(Conversation conversation)
    {
        if (conversation.Mode != ChatMode.AI_AUTO) return false;
        conversation.Mode = ChatMode.HUMAN_WAITING;
        conversation.PendingAiMessageId = null;
        conversation.IsReadByAdmin = false;
        Touch(conversation);
        return true;
    }

    public static bool EndHumanSupport(Conversation conversation)
    {
        if (conversation.Mode == ChatMode.AI_AUTO) return false;
        conversation.Mode = ChatMode.AI_AUTO;
        conversation.PendingAiMessageId = null; // Do not replay messages from the human support session.
        Touch(conversation);
        return true;
    }

    public static void AddMessage(Conversation conversation, ChatMessage message)
    {
        if (message.SenderRole == SenderRole.Admin)
        {
            conversation.Mode = ChatMode.HUMAN_ACTIVE;
            conversation.PendingAiMessageId = null;
            conversation.IsReadByAdmin = true;
        }
        else if (message.SenderRole == SenderRole.Customer)
        {
            conversation.IsReadByAdmin = false;
            conversation.PendingAiMessageId = conversation.Mode == ChatMode.AI_AUTO ? message.Id : null;
        }
        Touch(conversation);
        message.SentAt = conversation.UpdatedAt;
        var preview = string.IsNullOrEmpty(message.Content) ? "[Hình ảnh]" : message.Content;
        var length = Math.Min(500, preview.Length);
        if (length < preview.Length && char.IsHighSurrogate(preview[length - 1])) length--;
        conversation.LastMessage = preview[..length];
    }

    public static bool CanApplyAi(Conversation conversation, long revision, Guid messageId) =>
        conversation.Mode == ChatMode.AI_AUTO && conversation.Revision == revision &&
        conversation.PendingAiMessageId == messageId;

    public static void Touch(Conversation conversation)
    {
        conversation.Revision = checked(conversation.Revision + 1);
        var now = DateTime.UtcNow;
        conversation.UpdatedAt = now > conversation.UpdatedAt ? now : conversation.UpdatedAt.AddTicks(1);
    }

    public static ConversationResponse ToResponse(Conversation item) => ToResponse(item, item.Customer.FullName);

    public static ConversationResponse ToResponse(Conversation item, string customerName) => new(
        item.Id, item.CustomerId, item.Mode.ToString(), item.LastMessage,
        item.IsReadByAdmin, DateTime.SpecifyKind(item.UpdatedAt, DateTimeKind.Utc), item.Revision, customerName);

    public static ChatMessageResponse ToResponse(ChatMessage item) => new(
        item.Id, item.ConversationId, item.SenderId, item.SenderRole.ToString(), item.Content,
        item.ProductVariantId, item.AttachmentUrl, DateTime.SpecifyKind(item.SentAt, DateTimeKind.Utc));
}
