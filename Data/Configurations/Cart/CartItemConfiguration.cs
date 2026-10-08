using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Cart;

namespace TechStoreWebApi.Data.Configurations
{
    public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
    {
        public void Configure(EntityTypeBuilder<CartItem> builder)
        {
            builder.ToTable("cart_items", table => table.HasCheckConstraint("ck_cart_items_quantity", "[quantity] > 0"));
            builder.HasKey(item => item.Id);
            builder.Property(item => item.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(item => item.CartId).HasColumnName("cart_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(item => item.VariantId).HasColumnName("variant_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(item => item.Quantity).HasColumnName("quantity").IsRequired();
            builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(item => item.Cart).WithMany(cart => cart.Items).HasForeignKey(item => item.CartId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(item => item.Variant).WithMany(variant => variant.CartItems).HasForeignKey(item => item.VariantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(item => new { item.CartId, item.VariantId }).IsUnique().HasDatabaseName("ux_cart_items_cart_id_variant_id");
            builder.HasIndex(item => item.VariantId).HasDatabaseName("ix_cart_items_variant_id");
        }
    }
}
