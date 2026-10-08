using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Data.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("products", table =>
            {
                table.HasCheckConstraint("ck_products_warranty_months", "[warranty_months] >= 0");
                table.HasCheckConstraint("ck_products_status", "[status] IN ('ACTIVE', 'INACTIVE')");
            });
            builder.HasKey(product => product.Id);
            builder.Property(product => product.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(product => product.CategoryId).HasColumnName("category_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(product => product.BrandId).HasColumnName("brand_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(product => product.Name).HasColumnName("name").HasMaxLength(250).IsRequired();
            builder.Property(product => product.Slug).HasColumnName("slug").HasMaxLength(280).IsUnicode(false).IsRequired();
            builder.Property(product => product.Description).HasColumnName("description").HasColumnType("nvarchar(max)");
            builder.Property(product => product.WarrantyMonths).HasColumnName("warranty_months").IsRequired();
            builder.Property(product => product.Status).HasColumnName("status").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(product => product.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(product => product.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(product => product.Category).WithMany(category => category.Products).HasForeignKey(product => product.CategoryId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(product => product.Brand).WithMany(brand => brand.Products).HasForeignKey(product => product.BrandId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(product => product.Slug).IsUnique().HasDatabaseName("ux_products_slug");
            builder.HasIndex(product => product.CategoryId).HasDatabaseName("ix_products_category_id");
            builder.HasIndex(product => product.BrandId).HasDatabaseName("ix_products_brand_id");
        }
    }
}
