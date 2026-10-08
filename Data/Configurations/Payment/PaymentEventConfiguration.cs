using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Payment;

namespace TechStoreWebApi.Data.Configurations
{
    public class PaymentEventConfiguration : IEntityTypeConfiguration<PaymentEvent>
    {
        public void Configure(EntityTypeBuilder<PaymentEvent> builder)
        {
            builder.ToTable("payment_events");
            builder.HasKey(paymentEvent => paymentEvent.Id);
            builder.Property(paymentEvent => paymentEvent.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(paymentEvent => paymentEvent.PaymentId).HasColumnName("payment_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(paymentEvent => paymentEvent.ProviderEventId).HasColumnName("provider_event_id").HasMaxLength(150).IsUnicode(false).IsRequired();
            builder.Property(paymentEvent => paymentEvent.EventType).HasColumnName("event_type").HasMaxLength(100).IsUnicode(false).IsRequired();
            builder.Property(paymentEvent => paymentEvent.SignatureValid).HasColumnName("signature_valid").IsRequired();
            builder.Property(paymentEvent => paymentEvent.ProcessingStatus).HasColumnName("processing_status").HasMaxLength(30).IsUnicode(false).IsRequired();
            builder.Property(paymentEvent => paymentEvent.PayloadJson).HasColumnName("payload_json").HasColumnType("nvarchar(max)");
            builder.Property(paymentEvent => paymentEvent.ReceivedAt).HasColumnName("received_at").HasColumnType("datetime2").IsRequired();
            builder.Property(paymentEvent => paymentEvent.ProcessedAt).HasColumnName("processed_at").HasColumnType("datetime2");
            builder.HasOne(paymentEvent => paymentEvent.Payment).WithMany(payment => payment.Events).HasForeignKey(paymentEvent => paymentEvent.PaymentId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(paymentEvent => paymentEvent.ProviderEventId).IsUnique().HasDatabaseName("ux_payment_events_provider_event_id");
            builder.HasIndex(paymentEvent => paymentEvent.PaymentId).HasDatabaseName("ix_payment_events_payment_id");
        }
    }
}
