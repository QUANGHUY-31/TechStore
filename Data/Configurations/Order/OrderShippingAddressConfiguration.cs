using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Order;

namespace TechStoreWebApi.Data.Configurations
{
    public class OrderShippingAddressConfiguration : IEntityTypeConfiguration<OrderShippingAddress>
    {
        public void Configure(EntityTypeBuilder<OrderShippingAddress> builder)
        {
            builder.ToTable("order_shipping_addresses");
            builder.HasKey(address => address.Id);
            builder.Property(address => address.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(address => address.OrderId).HasColumnName("order_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(address => address.ReceiverName).HasColumnName("receiver_name").HasMaxLength(150).IsRequired();
            builder.Property(address => address.ReceiverPhone).HasColumnName("receiver_phone").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(address => address.Province).HasColumnName("province").HasMaxLength(100).IsRequired();
            builder.Property(address => address.ProvinceCode).HasColumnName("province_code").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(address => address.District).HasColumnName("district").HasMaxLength(100).IsRequired();
            builder.Property(address => address.DistrictCode).HasColumnName("district_code").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(address => address.Ward).HasColumnName("ward").HasMaxLength(100).IsRequired();
            builder.Property(address => address.WardCode).HasColumnName("ward_code").HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(address => address.AddressLine).HasColumnName("address_line").HasMaxLength(500).IsRequired();
            builder.HasOne(address => address.Order).WithOne(order => order.ShippingAddress).HasForeignKey<OrderShippingAddress>(address => address.OrderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(address => address.OrderId).IsUnique().HasDatabaseName("ux_order_shipping_addresses_order_id");
        }
    }
}
