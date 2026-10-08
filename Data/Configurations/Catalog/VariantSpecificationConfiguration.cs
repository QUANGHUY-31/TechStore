using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Data.Configurations
{
    public class VariantSpecificationConfiguration : IEntityTypeConfiguration<VariantSpecification>
    {
        public void Configure(EntityTypeBuilder<VariantSpecification> builder)
        {
            builder.ToTable("variant_specifications");
            builder.HasKey(specification => specification.Id);
            builder.Property(specification => specification.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(specification => specification.VariantId).HasColumnName("variant_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(specification => specification.SpecName).HasColumnName("spec_name").HasMaxLength(150).IsRequired();
            builder.Property(specification => specification.SpecValue).HasColumnName("spec_value").HasMaxLength(500).IsRequired();
            builder.Property(specification => specification.Unit).HasColumnName("unit").HasMaxLength(50);
            builder.HasOne(specification => specification.Variant).WithMany(variant => variant.Specifications).HasForeignKey(specification => specification.VariantId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(specification => new { specification.VariantId, specification.SpecName }).IsUnique().HasDatabaseName("ux_variant_specifications_variant_id_spec_name");
        }
    }
}
