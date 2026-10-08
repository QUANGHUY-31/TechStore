using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Data.Configurations
{
    public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
    {
        public void Configure(EntityTypeBuilder<ProductImage> builder)
        {
            builder.ToTable("product_images", table => table.HasCheckConstraint("ck_product_images_sort_order", "[sort_order] >= 0"));
            builder.HasKey(image => image.Id);
            builder.Property(image => image.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(image => image.ProductId).HasColumnName("product_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(image => image.VariantId).HasColumnName("variant_id").HasColumnType("uniqueidentifier");
            builder.Property(image => image.ImageUrl).HasColumnName("image_url").HasMaxLength(1000).IsRequired();
            builder.Property(image => image.IsPrimary).HasColumnName("is_primary").IsRequired();
            builder.Property(image => image.SortOrder).HasColumnName("sort_order").IsRequired();
            builder.Property(image => image.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(image => image.Product).WithMany(product => product.Images).HasForeignKey(image => image.ProductId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(image => image.Variant).WithMany(variant => variant.Images).HasForeignKey(image => image.VariantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(image => new { image.ProductId, image.SortOrder }).HasDatabaseName("ix_product_images_product_id_sort_order");
            builder.HasIndex(image => image.VariantId).HasDatabaseName("ix_product_images_variant_id");
        }
    }
}
