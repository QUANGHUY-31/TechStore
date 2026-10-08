using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Inventory;

namespace TechStoreWebApi.Data.Configurations
{
    public class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
    {
        public void Configure(EntityTypeBuilder<Inventory> builder)
        {
            builder.ToTable("inventory", table =>
            {
                table.HasCheckConstraint("ck_inventory_on_hand", "[on_hand] >= 0");
                table.HasCheckConstraint("ck_inventory_reserved", "[reserved] >= 0 AND [reserved] <= [on_hand]");
                table.HasCheckConstraint("ck_inventory_low_stock_threshold", "[low_stock_threshold] >= 0");
            });
            builder.HasKey(inventory => inventory.VariantId);
            builder.Property(inventory => inventory.VariantId).HasColumnName("variant_id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(inventory => inventory.OnHand).HasColumnName("on_hand").IsRequired();
            builder.Property(inventory => inventory.Reserved).HasColumnName("reserved").IsRequired();
            builder.Property(inventory => inventory.LowStockThreshold).HasColumnName("low_stock_threshold").IsRequired();
            builder.Property(inventory => inventory.Version).HasColumnName("version").HasColumnType("bigint").IsConcurrencyToken().IsRequired();
            builder.Property(inventory => inventory.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.Ignore(inventory => inventory.Available);
            builder.HasOne(inventory => inventory.Variant).WithOne(variant => variant.Inventory).HasForeignKey<Inventory>(inventory => inventory.VariantId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
