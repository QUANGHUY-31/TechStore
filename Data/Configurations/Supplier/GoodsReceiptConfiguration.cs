using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Supplier;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class GoodsReceiptConfiguration : IEntityTypeConfiguration<GoodsReceipt>
    {
        public void Configure(EntityTypeBuilder<GoodsReceipt> builder)
        {
            builder.ToTable("goods_receipts");
            builder.HasKey(receipt => receipt.Id);
            builder.Property(receipt => receipt.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(receipt => receipt.ReceiptCode).HasColumnName("receipt_code").HasMaxLength(50).IsUnicode(false).IsRequired();
            builder.Property(receipt => receipt.SupplierId).HasColumnName("supplier_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(receipt => receipt.CreatedByUserId).HasColumnName("created_by_user_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(receipt => receipt.Status).HasColumnName("status").HasConversion(status => status.ToString().ToUpperInvariant(), value => Enum.Parse<GoodsReceiptStatus>(value, true)).HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(receipt => receipt.Note).HasColumnName("note").HasColumnType("nvarchar(max)");
            builder.Property(receipt => receipt.ReceivedAt).HasColumnName("received_at").HasColumnType("datetime2");
            builder.Property(receipt => receipt.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(receipt => receipt.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(receipt => receipt.Supplier).WithMany(supplier => supplier.GoodsReceipts).HasForeignKey(receipt => receipt.SupplierId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(receipt => receipt.CreatedByUser).WithMany(user => user.GoodsReceipts).HasForeignKey(receipt => receipt.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(receipt => receipt.ReceiptCode).IsUnique().HasDatabaseName("ux_goods_receipts_receipt_code");
            builder.HasIndex(receipt => receipt.SupplierId).HasDatabaseName("ix_goods_receipts_supplier_id");
        }
    }
}
