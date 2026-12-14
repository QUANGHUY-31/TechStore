using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Chat;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
    {
        public void Configure(EntityTypeBuilder<ChatMessage> builder)
        {
            builder.ToTable("chat_messages", table =>
            {
                table.HasCheckConstraint("ck_chat_messages_sender_role", "[sender_role] IN ('CUSTOMER', 'ADMIN', 'AI', 'SYSTEM')");
            });
            builder.HasKey(message => message.Id);
            builder.Property(message => message.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(message => message.ConversationId).HasColumnName("conversation_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(message => message.SenderId).HasColumnName("sender_id").HasColumnType("uniqueidentifier").IsRequired(false);
            builder.Property(message => message.SenderRole).HasColumnName("sender_role").HasConversion(role => role.ToString().ToUpperInvariant(), value => Enum.Parse<SenderRole>(value, true)).HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(message => message.Content).HasColumnName("content").HasColumnType("nvarchar(max)").IsRequired();
            builder.Property(message => message.ProductVariantId).HasColumnName("product_variant_id").HasColumnType("uniqueidentifier").IsRequired(false);
            builder.Property(message => message.AttachmentUrl).HasColumnName("attachment_url").HasMaxLength(1000).IsRequired(false);
            builder.Property(message => message.SentAt).HasColumnName("sent_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(message => message.Conversation).WithMany(conversation => conversation.Messages).HasForeignKey(message => message.ConversationId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(message => message.Sender).WithMany(user => user.ChatMessages).HasForeignKey(message => message.SenderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(message => message.ProductVariant).WithMany(variant => variant.ChatMessages).HasForeignKey(message => message.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(message => new { message.ConversationId, message.SentAt }).HasDatabaseName("ix_chat_messages_conversation_id_sent_at");
            builder.HasIndex(message => message.SenderId).HasDatabaseName("ix_chat_messages_sender_id");
            builder.HasIndex(message => message.ProductVariantId).HasDatabaseName("ix_chat_messages_product_variant_id");
        }
    }
}
