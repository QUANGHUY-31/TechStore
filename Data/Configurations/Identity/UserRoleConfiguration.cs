using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Identity;

namespace TechStoreWebApi.Data.Configurations
{
    public class UserRoleConfiguration
        : IEntityTypeConfiguration<UserRole>
    {
        public void Configure(EntityTypeBuilder<UserRole> builder)
        {
            builder.ToTable("user_roles");

            builder.HasKey(userRole => new
            {
                userRole.UserId,
                userRole.RoleId
            });

            builder.Property(userRole => userRole.UserId)
                .HasColumnName("user_id")
                .HasColumnType("uniqueidentifier")
                .IsRequired();

            builder.Property(userRole => userRole.RoleId)
                .HasColumnName("role_id")
                .HasColumnType("smallint")
                .IsRequired();

            builder.HasOne(userRole => userRole.User)
                .WithMany(user => user.UserRoles)
                .HasForeignKey(userRole => userRole.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(userRole => userRole.Role)
                .WithMany(role => role.UserRoles)
                .HasForeignKey(userRole => userRole.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(userRole => userRole.RoleId)
                .HasDatabaseName("ix_user_roles_role_id");
        }
    }
}