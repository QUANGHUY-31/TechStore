using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Identity;

namespace TechStoreWebApi.Data.Configurations
{
    public class AddressConfiguration : IEntityTypeConfiguration<Address>
    {
        public void Configure(EntityTypeBuilder<Address> builder)
        {
            builder.ToTable("addresses");
            builder.HasKey(address => address.Id);

            builder.Property(address => address.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(address => address.UserId).HasColumnName("user_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(address => address.ReceiverName).HasColumnName("receiver_name").HasMaxLength(150).IsRequired();
            builder.Property(address => address.ReceiverPhone).HasColumnName("receiver_phone").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(address => address.Province).HasColumnName("province").HasMaxLength(100).IsRequired();
            builder.Property(address => address.ProvinceCode).HasColumnName("province_code").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(address => address.District).HasColumnName("district").HasMaxLength(100).IsRequired();
            builder.Property(address => address.DistrictCode).HasColumnName("district_code").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(address => address.Ward).HasColumnName("ward").HasMaxLength(100).IsRequired();
            builder.Property(address => address.WardCode).HasColumnName("ward_code").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(address => address.AddressLine).HasColumnName("address_line").HasMaxLength(500).IsRequired();
            builder.Property(address => address.IsDefault).HasColumnName("is_default").IsRequired();
            builder.Property(address => address.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(address => address.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();

            builder.HasOne(address => address.User).WithMany(user => user.Addresses).HasForeignKey(address => address.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(address => address.UserId).HasDatabaseName("ix_addresses_user_id");
        }
    }
}
