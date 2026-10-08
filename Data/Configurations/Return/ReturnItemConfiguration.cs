using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Return;

namespace TechStoreWebApi.Data.Configurations
{
    public class ReturnItemConfiguration : IEntityTypeConfiguration<ReturnItem>
    {
        public void Configure(EntityTypeBuilder<ReturnItem> builder)
        {
            builder.ToTable("return_items", table =>
            {
                table.HasCheckConstraint("ck_return_items_quantity", "[quantity] > 0");
                table.HasCheckConstraint("ck_return_items_restock_quantity", "[restock_quantity] >= 0 AND [restock_quantity] <= [quantity]");
            });
            builder.HasKey(item => item.Id);
            builder.Property(item => item.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(item => item.ReturnId).HasColumnName("return_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(item => item.OrderItemId).HasColumnName("order_item_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(item => item.Quantity).HasColumnName("quantity").IsRequired();
            builder.Property(item => item.Condition).HasColumnName("condition").HasMaxLength(50).IsUnicode(false).IsRequired();
            builder.Property(item => item.RestockQuantity).HasColumnName("restock_quantity").IsRequired();
            builder.Property(item => item.Note).HasColumnName("note").HasColumnType("nvarchar(max)");
            builder.HasOne(item => item.Return).WithMany(returnRequest => returnRequest.Items).HasForeignKey(item => item.ReturnId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(item => item.OrderItem).WithMany(orderItem => orderItem.ReturnItems).HasForeignKey(item => item.OrderItemId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(item => new { item.ReturnId, item.OrderItemId }).IsUnique().HasDatabaseName("ux_return_items_return_id_order_item_id");
            builder.HasIndex(item => item.OrderItemId).HasDatabaseName("ix_return_items_order_item_id");
        }
    }
}
