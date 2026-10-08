using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Supplier;

namespace TechStoreWebApi.Data.Configurations
{
    public class GoodsReceiptItemConfiguration : IEntityTypeConfiguration<GoodsReceiptItem>
    {
        public void Configure(EntityTypeBuilder<GoodsReceiptItem> builder)
        {
            builder.ToTable("goods_receipt_items", table =>
            {
                table.HasCheckConstraint("ck_goods_receipt_items_quantity", "[quantity] > 0");
                table.HasCheckConstraint("ck_goods_receipt_items_unit_cost", "[unit_cost] >= 0");
            });
            builder.HasKey(item => item.Id);
            builder.Property(item => item.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(item => item.GoodsReceiptId).HasColumnName("goods_receipt_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(item => item.VariantId).HasColumnName("variant_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(item => item.Quantity).HasColumnName("quantity").IsRequired();
            builder.Property(item => item.UnitCost).HasColumnName("unit_cost").HasColumnType("decimal(18,2)").IsRequired();
            builder.HasOne(item => item.GoodsReceipt).WithMany(receipt => receipt.Items).HasForeignKey(item => item.GoodsReceiptId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(item => item.Variant).WithMany(variant => variant.GoodsReceiptItems).HasForeignKey(item => item.VariantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(item => new { item.GoodsReceiptId, item.VariantId }).IsUnique().HasDatabaseName("ux_goods_receipt_items_receipt_id_variant_id");
            builder.HasIndex(item => item.VariantId).HasDatabaseName("ix_goods_receipt_items_variant_id");
        }
    }
}
