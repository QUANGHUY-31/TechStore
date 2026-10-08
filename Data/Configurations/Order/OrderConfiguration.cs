using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.ToTable("orders", table =>
            {
                table.HasCheckConstraint("ck_orders_totals", "[subtotal] >= 0 AND [discount_total] >= 0 AND [shipping_fee] >= 0 AND [grand_total] >= 0");
            });
            builder.HasKey(order => order.Id);
            builder.Property(order => order.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(order => order.OrderCode).HasColumnName("order_code").HasMaxLength(50).IsUnicode(false).IsRequired();
            builder.Property(order => order.CustomerId).HasColumnName("customer_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(order => order.Status).HasColumnName("status").HasConversion(status => status.ToString().ToUpperInvariant(), value => Enum.Parse<OrderStatus>(value, true)).HasMaxLength(30).IsUnicode(false).IsRequired();
            builder.Property(order => order.Subtotal).HasColumnName("subtotal").HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(order => order.DiscountTotal).HasColumnName("discount_total").HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(order => order.ShippingFee).HasColumnName("shipping_fee").HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(order => order.GrandTotal).HasColumnName("grand_total").HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(order => order.Note).HasColumnName("note").HasColumnType("nvarchar(max)");
            builder.Property(order => order.PaymentExpiresAt).HasColumnName("payment_expires_at").HasColumnType("datetime2");
            builder.Property(order => order.ConfirmedAt).HasColumnName("confirmed_at").HasColumnType("datetime2");
            builder.Property(order => order.CompletedAt).HasColumnName("completed_at").HasColumnType("datetime2");
            builder.Property(order => order.CancelledAt).HasColumnName("cancelled_at").HasColumnType("datetime2");
            builder.Property(order => order.CancelReason).HasColumnName("cancel_reason").HasMaxLength(1000);
            builder.Property(order => order.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(order => order.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(order => order.Customer).WithMany(user => user.Orders).HasForeignKey(order => order.CustomerId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(order => order.OrderCode).IsUnique().HasDatabaseName("ux_orders_order_code");
            builder.HasIndex(order => order.CustomerId).HasDatabaseName("ix_orders_customer_id");
            builder.HasIndex(order => order.Status).HasDatabaseName("ix_orders_status");
            builder.HasIndex(order => order.CreatedAt).HasDatabaseName("ix_orders_created_at");
        }
    }
}
