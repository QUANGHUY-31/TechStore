using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Order;

namespace TechStoreWebApi.Data.Configurations
{
    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.ToTable("order_items", table =>
            {
                table.HasCheckConstraint("ck_order_items_quantity", "[quantity] > 0");
                table.HasCheckConstraint("ck_order_items_unit_price", "[unit_price] >= 0");
                table.HasCheckConstraint("ck_order_items_line_total", "[line_total] >= 0");
            });
            builder.HasKey(item => item.Id);
            builder.Property(item => item.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(item => item.OrderId).HasColumnName("order_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(item => item.VariantId).HasColumnName("variant_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(item => item.SkuSnapshot).HasColumnName("sku_snapshot").HasMaxLength(100).IsUnicode(false).IsRequired();
            builder.Property(item => item.ProductNameSnapshot).HasColumnName("product_name_snapshot").HasMaxLength(250).IsRequired();
            builder.Property(item => item.VariantNameSnapshot).HasColumnName("variant_name_snapshot").HasMaxLength(250).IsRequired();
            builder.Property(item => item.UnitPrice).HasColumnName("unit_price").HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(item => item.Quantity).HasColumnName("quantity").IsRequired();
            builder.Property(item => item.LineTotal).HasColumnName("line_total").HasColumnType("decimal(18,2)").IsRequired();
            builder.HasOne(item => item.Order).WithMany(order => order.Items).HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(item => item.Variant).WithMany(variant => variant.OrderItems).HasForeignKey(item => item.VariantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(item => item.OrderId).HasDatabaseName("ix_order_items_order_id");
            builder.HasIndex(item => item.VariantId).HasDatabaseName("ix_order_items_variant_id");
        }
    }
}
