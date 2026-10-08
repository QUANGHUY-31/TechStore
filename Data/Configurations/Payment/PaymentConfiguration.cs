using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("payments", table => table.HasCheckConstraint("ck_payments_amount", "[amount] >= 0"));
            builder.HasKey(payment => payment.Id);
            builder.Property(payment => payment.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(payment => payment.OrderId).HasColumnName("order_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(payment => payment.Method).HasColumnName("method").HasConversion(method => method.ToString().ToUpperInvariant(), value => Enum.Parse<PaymentMethod>(value, true)).HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(payment => payment.Provider).HasColumnName("provider").HasMaxLength(100).IsUnicode(false).IsRequired();
            builder.Property(payment => payment.Status).HasColumnName("status").HasConversion(status => status.ToString().ToUpperInvariant(), value => Enum.Parse<PaymentStatus>(value, true)).HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(payment => payment.Amount).HasColumnName("amount").HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(payment => payment.PaymentReference).HasColumnName("payment_reference").HasMaxLength(150).IsUnicode(false).IsRequired();
            builder.Property(payment => payment.ProviderTransactionId).HasColumnName("provider_transaction_id").HasMaxLength(150).IsUnicode(false);
            builder.Property(payment => payment.ExpiresAt).HasColumnName("expires_at").HasColumnType("datetime2");
            builder.Property(payment => payment.PaidAt).HasColumnName("paid_at").HasColumnType("datetime2");
            builder.Property(payment => payment.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(payment => payment.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(payment => payment.Order).WithMany(order => order.Payments).HasForeignKey(payment => payment.OrderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(payment => payment.OrderId).HasDatabaseName("ix_payments_order_id");
            builder.HasIndex(payment => payment.PaymentReference).IsUnique().HasDatabaseName("ux_payments_payment_reference");
            builder.HasIndex(payment => payment.ProviderTransactionId).IsUnique().HasFilter("[provider_transaction_id] IS NOT NULL").HasDatabaseName("ux_payments_provider_transaction_id");
        }
    }
}
