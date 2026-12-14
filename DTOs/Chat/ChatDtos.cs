using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Chat;

public sealed record SendChatMessageRequest
{
    [MaxLength(8000)]
    public string Content { get; init; } = string.Empty;
    public Guid? ProductVariantId { get; init; }
    [MaxLength(1000)]
    public string? AttachmentUrl { get; init; }
}

public sealed record ConversationResponse(
    Guid Id, Guid CustomerId, string Mode, string LastMessage,
    bool IsReadByAdmin, DateTime UpdatedAt, long Revision, string CustomerName);

public sealed record ChatMessageResponse(
    Guid Id, Guid ConversationId, Guid? SenderId, string SenderRole,
    string Content, Guid? ProductVariantId, string? AttachmentUrl, DateTime SentAt);

public sealed record ChatUpdate(
    ConversationResponse Conversation, ChatMessageResponse? Message = null,
    string? SupportReason = null);
