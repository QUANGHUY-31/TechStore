using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("users", table =>
            {
                table.HasCheckConstraint(
                    "ck_users_status",
                    "[status] IN ('ACTIVE', 'LOCKED', 'DISABLED')");
            });

            builder.HasKey(user => user.Id);

            builder.Property(user => user.Id)
                .HasColumnName("id")
                .HasColumnType("uniqueidentifier")
                .ValueGeneratedNever();

            builder.Property(user => user.Email)
                .HasColumnName("email")
                .HasMaxLength(254)
                .IsRequired();

            builder.Property(user => user.Phone)
                .HasColumnName("phone")
                .HasMaxLength(20)
                .IsUnicode(false)
                .IsRequired(false);

            builder.Property(user => user.PasswordHash)
                .HasColumnName("password_hash")
                .HasMaxLength(512)
                .IsUnicode(false)
                .IsRequired();

            builder.Property(user => user.FullName)
                .HasColumnName("full_name")
                .HasMaxLength(150)
                .IsRequired();

            builder.Property(user => user.Status)
                .HasColumnName("status")
                .HasConversion(
                    status => status.ToString().ToUpperInvariant(),
                    value => System.Enum.Parse<UserStatus>(value, true))
                .HasMaxLength(20)
                .IsUnicode(false)
                .IsRequired();

            builder.Property(user => user.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(user => user.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(user => user.LastLoginAt)
                .HasColumnName("last_login_at")
                .HasColumnType("datetime2")
                .IsRequired(false);

            builder.HasIndex(user => user.Email)
                .IsUnique()
                .HasDatabaseName("ux_users_email");

            builder.HasIndex(user => user.Phone)
                .IsUnique()
                .HasFilter("[phone] IS NOT NULL")
                .HasDatabaseName("ux_users_phone");
        }
    }
}