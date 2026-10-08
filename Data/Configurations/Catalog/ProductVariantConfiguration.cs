using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Data.Configurations
{
    public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
    {
        public void Configure(EntityTypeBuilder<ProductVariant> builder)
        {
            builder.ToTable("product_variants", table =>
            {
                table.HasCheckConstraint("ck_product_variants_price", "[price] >= 0");
                table.HasCheckConstraint("ck_product_variants_weight", "[weight_grams] > 0");
                table.HasCheckConstraint("ck_product_variants_dimensions", "[length_cm] > 0 AND [width_cm] > 0 AND [height_cm] > 0");
                table.HasCheckConstraint("ck_product_variants_status", "[status] IN ('ACTIVE', 'INACTIVE')");
            });
            builder.HasKey(variant => variant.Id);
            builder.Property(variant => variant.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(variant => variant.ProductId).HasColumnName("product_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(variant => variant.Sku).HasColumnName("sku").HasMaxLength(100).IsUnicode(false).IsRequired();
            builder.Property(variant => variant.VariantName).HasColumnName("variant_name").HasMaxLength(250).IsRequired();
            builder.Property(variant => variant.Price).HasColumnName("price").HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(variant => variant.WeightGrams).HasColumnName("weight_grams").IsRequired();
            builder.Property(variant => variant.LengthCm).HasColumnName("length_cm").HasColumnType("decimal(10,2)").IsRequired();
            builder.Property(variant => variant.WidthCm).HasColumnName("width_cm").HasColumnType("decimal(10,2)").IsRequired();
            builder.Property(variant => variant.HeightCm).HasColumnName("height_cm").HasColumnType("decimal(10,2)").IsRequired();
            builder.Property(variant => variant.Status).HasColumnName("status").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(variant => variant.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(variant => variant.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(variant => variant.Product).WithMany(product => product.Variants).HasForeignKey(variant => variant.ProductId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(variant => variant.Sku).IsUnique().HasDatabaseName("ux_product_variants_sku");
            builder.HasIndex(variant => variant.ProductId).HasDatabaseName("ix_product_variants_product_id");
        }
    }
}
