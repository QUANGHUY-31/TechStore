using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Data.Configurations
{
    public class BrandConfiguration : IEntityTypeConfiguration<Brand>
    {
        public void Configure(EntityTypeBuilder<Brand> builder)
        {
            builder.ToTable("brands", table => table.HasCheckConstraint("ck_brands_status", "[status] IN ('ACTIVE', 'INACTIVE')"));
            builder.HasKey(brand => brand.Id);
            builder.Property(brand => brand.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(brand => brand.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            builder.Property(brand => brand.Slug).HasColumnName("slug").HasMaxLength(180).IsUnicode(false).IsRequired();
            builder.Property(brand => brand.LogoUrl).HasColumnName("logo_url").HasMaxLength(1000);
            builder.Property(brand => brand.Status).HasColumnName("status").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(brand => brand.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(brand => brand.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasIndex(brand => brand.Name).IsUnique().HasDatabaseName("ux_brands_name");
            builder.HasIndex(brand => brand.Slug).IsUnique().HasDatabaseName("ux_brands_slug");
        }
    }
}
