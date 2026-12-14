using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Data.Configurations
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("categories", table =>
            {
                table.HasCheckConstraint("ck_categories_status", "[status] IN ('ACTIVE', 'INACTIVE')");
                table.HasCheckConstraint("ck_categories_sort_order", "[sort_order] >= 0");
                table.HasCheckConstraint("ck_categories_parent_not_self", "[parent_id] IS NULL OR [parent_id] <> [id]");
            });
            builder.HasKey(category => category.Id);
            builder.Property(category => category.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(category => category.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            builder.Property(category => category.Slug).HasColumnName("slug").HasMaxLength(180).IsUnicode(false).IsRequired();
            builder.Property(category => category.ParentId).HasColumnName("parent_id").HasColumnType("uniqueidentifier");
            builder.Property(category => category.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            builder.HasIndex(category => new { category.ParentId, category.SortOrder }).HasDatabaseName("ix_categories_parent_sort_order");
            builder.Property(category => category.Status).HasColumnName("status").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(category => category.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(category => category.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(category => category.Parent).WithMany(category => category.Children).HasForeignKey(category => category.ParentId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(category => category.Slug).IsUnique().HasDatabaseName("ux_categories_slug");
            builder.HasIndex(category => category.ParentId).HasDatabaseName("ix_categories_parent_id");
        }
    }
}
