using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Chat;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
    {
        public void Configure(EntityTypeBuilder<Conversation> builder)
        {
            builder.ToTable("conversations", table =>
            {
                table.HasCheckConstraint("ck_conversations_mode", "[mode] IN ('AI_AUTO', 'HUMAN_WAITING', 'HUMAN_ACTIVE')");
            });
            builder.HasKey(conversation => conversation.Id);
            builder.Property(conversation => conversation.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(conversation => conversation.CustomerId).HasColumnName("customer_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(conversation => conversation.Mode).HasColumnName("mode").HasConversion<string>().HasMaxLength(20).IsUnicode(false).HasDefaultValue(ChatMode.AI_AUTO).IsRequired();
            builder.Property(conversation => conversation.LastMessage).HasColumnName("last_message").HasMaxLength(500).IsRequired();
            builder.Property(conversation => conversation.IsReadByAdmin).HasColumnName("is_read_by_admin").HasDefaultValue(false).IsRequired();
            builder.Property(conversation => conversation.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.Property(conversation => conversation.Revision).HasColumnName("revision").HasDefaultValue(0L).IsConcurrencyToken();
            builder.Property(conversation => conversation.PendingAiMessageId).HasColumnName("pending_ai_message_id").HasColumnType("uniqueidentifier");
            builder.HasIndex(conversation => conversation.PendingAiMessageId).HasFilter("[pending_ai_message_id] IS NOT NULL").HasDatabaseName("ix_conversations_pending_ai_message_id");
            builder.HasOne(conversation => conversation.Customer).WithMany(user => user.Conversations).HasForeignKey(conversation => conversation.CustomerId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(conversation => new { conversation.CustomerId, conversation.UpdatedAt }).HasDatabaseName("ix_conversations_customer_id_updated_at");
            builder.HasIndex(conversation => new { conversation.Mode, conversation.UpdatedAt }).HasDatabaseName("ix_conversations_mode_updated_at");
            builder.HasIndex(conversation => new { conversation.IsReadByAdmin, conversation.UpdatedAt }).HasDatabaseName("ix_conversations_is_read_by_admin_updated_at");
        }
    }
}
