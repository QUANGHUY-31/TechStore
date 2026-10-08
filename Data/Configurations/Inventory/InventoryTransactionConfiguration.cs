using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class InventoryTransactionConfiguration : IEntityTypeConfiguration<InventoryTransaction>
    {
        public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
        {
            builder.ToTable("inventory_transactions");
            builder.HasKey(transaction => transaction.Id);
            builder.Property(transaction => transaction.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(transaction => transaction.VariantId).HasColumnName("variant_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(transaction => transaction.Type).HasColumnName("type").HasConversion(type => type.ToString().ToUpperInvariant(), value => Enum.Parse<InventoryTransactionType>(value, true)).HasMaxLength(30).IsUnicode(false).IsRequired();
            builder.Property(transaction => transaction.OnHandDelta).HasColumnName("on_hand_delta").IsRequired();
            builder.Property(transaction => transaction.ReservedDelta).HasColumnName("reserved_delta").IsRequired();
            builder.Property(transaction => transaction.OrderId).HasColumnName("order_id").HasColumnType("uniqueidentifier");
            builder.Property(transaction => transaction.GoodsReceiptId).HasColumnName("goods_receipt_id").HasColumnType("uniqueidentifier");
            builder.Property(transaction => transaction.CreatedByUserId).HasColumnName("created_by_user_id").HasColumnType("uniqueidentifier");
            builder.Property(transaction => transaction.Note).HasColumnName("note").HasColumnType("nvarchar(max)");
            builder.Property(transaction => transaction.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(transaction => transaction.Variant).WithMany(variant => variant.InventoryTransactions).HasForeignKey(transaction => transaction.VariantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(transaction => transaction.Order).WithMany(order => order.InventoryTransactions).HasForeignKey(transaction => transaction.OrderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(transaction => transaction.GoodsReceipt).WithMany(receipt => receipt.InventoryTransactions).HasForeignKey(transaction => transaction.GoodsReceiptId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(transaction => transaction.CreatedByUser).WithMany(user => user.InventoryTransactions).HasForeignKey(transaction => transaction.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(transaction => new { transaction.VariantId, transaction.CreatedAt }).HasDatabaseName("ix_inventory_transactions_variant_id_created_at");
            builder.HasIndex(transaction => transaction.OrderId).HasDatabaseName("ix_inventory_transactions_order_id");
            builder.HasIndex(transaction => transaction.GoodsReceiptId).HasDatabaseName("ix_inventory_transactions_goods_receipt_id");
        }
    }
}
