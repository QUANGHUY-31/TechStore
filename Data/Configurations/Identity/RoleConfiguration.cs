using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Identity;

namespace TechStoreWebApi.Data.Configurations
{
    public class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            builder.ToTable("roles");

            builder.HasKey(role => role.Id);

            builder.Property(role => role.Id)
                .HasColumnName("id")
                .HasColumnType("smallint")
                .ValueGeneratedNever();

            builder.Property(role => role.Name)
                .HasColumnName("name")
                .HasMaxLength(50)
                .IsUnicode(false)
                .IsRequired();

            builder.HasIndex(role => role.Name)
                .IsUnique()
                .HasDatabaseName("ux_roles_name");
        }
    }
}