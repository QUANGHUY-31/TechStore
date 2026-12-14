using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Models.Entities.Chat
{
    public class ChatMessage
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid ConversationId { get; set; }

        public Guid? SenderId { get; set; }

        public SenderRole SenderRole { get; set; }

        public string Content { get; set; } = string.Empty;

        public Guid? ProductVariantId { get; set; }

        public string? AttachmentUrl { get; set; }

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        public Conversation Conversation { get; set; } = null!;

        public User? Sender { get; set; }

        public ProductVariant? ProductVariant { get; set; }
    }
}
