using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Models.Entities.Chat
{
    public class Conversation
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid CustomerId { get; set; }

        public ChatMode Mode { get; set; } = ChatMode.AI_AUTO;

        public string LastMessage { get; set; } = string.Empty;

        public bool IsReadByAdmin { get; set; } = false;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Invalidates AI work captured before a message or mode change.
        public long Revision { get; set; }

        // Persisted work marker so a restart does not lose an unanswered customer message.
        public Guid? PendingAiMessageId { get; set; }

        public User Customer { get; set; } = null!;

        public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    }
}
