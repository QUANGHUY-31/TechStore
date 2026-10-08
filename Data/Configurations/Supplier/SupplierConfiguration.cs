using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Supplier;

namespace TechStoreWebApi.Data.Configurations
{
    public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
    {
        public void Configure(EntityTypeBuilder<Supplier> builder)
        {
            builder.ToTable("suppliers", table => table.HasCheckConstraint("ck_suppliers_status", "[status] IN ('ACTIVE', 'INACTIVE')"));
            builder.HasKey(supplier => supplier.Id);
            builder.Property(supplier => supplier.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(supplier => supplier.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            builder.Property(supplier => supplier.Phone).HasColumnName("phone").HasMaxLength(20).IsUnicode(false);
            builder.Property(supplier => supplier.Email).HasColumnName("email").HasMaxLength(254).IsUnicode(false);
            builder.Property(supplier => supplier.Address).HasColumnName("address").HasColumnType("nvarchar(max)");
            builder.Property(supplier => supplier.Status).HasColumnName("status").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(supplier => supplier.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(supplier => supplier.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasIndex(supplier => supplier.Name).HasDatabaseName("ix_suppliers_name");
        }
    }
}
