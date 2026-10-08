using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Cart;

namespace TechStoreWebApi.Data.Configurations
{
    public class CartConfiguration : IEntityTypeConfiguration<Cart>
    {
        public void Configure(EntityTypeBuilder<Cart> builder)
        {
            builder.ToTable("carts", table => table.HasCheckConstraint("ck_carts_status", "[status] IN ('ACTIVE', 'CHECKED_OUT', 'ABANDONED')"));
            builder.HasKey(cart => cart.Id);
            builder.Property(cart => cart.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(cart => cart.UserId).HasColumnName("user_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(cart => cart.Status).HasColumnName("status").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(cart => cart.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(cart => cart.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(cart => cart.User).WithMany(user => user.Carts).HasForeignKey(cart => cart.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(cart => cart.UserId).HasDatabaseName("ix_carts_user_id");
            builder.HasIndex(cart => new { cart.UserId, cart.Status }).HasDatabaseName("ix_carts_user_id_status");
        }
    }
}
