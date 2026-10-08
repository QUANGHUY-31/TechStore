using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
    {
        public void Configure(EntityTypeBuilder<Shipment> builder)
        {
            builder.ToTable("shipments", table => table.HasCheckConstraint("ck_shipments_shipping_fee", "[shipping_fee] >= 0"));
            builder.HasKey(shipment => shipment.Id);
            builder.Property(shipment => shipment.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(shipment => shipment.OrderId).HasColumnName("order_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(shipment => shipment.Provider).HasColumnName("provider").HasMaxLength(100).IsUnicode(false).IsRequired();
            builder.Property(shipment => shipment.ServiceCode).HasColumnName("service_code").HasMaxLength(100).IsUnicode(false);
            builder.Property(shipment => shipment.ProviderOrderCode).HasColumnName("provider_order_code").HasMaxLength(150).IsUnicode(false);
            builder.Property(shipment => shipment.TrackingCode).HasColumnName("tracking_code").HasMaxLength(150).IsUnicode(false);
            builder.Property(shipment => shipment.ShippingFee).HasColumnName("shipping_fee").HasColumnType("decimal(18,2)").IsRequired();
            builder.Property(shipment => shipment.Status).HasColumnName("status").HasConversion(status => status.ToString().ToUpperInvariant(), value => Enum.Parse<ShipmentStatus>(value, true)).HasMaxLength(30).IsUnicode(false).IsRequired();
            builder.Property(shipment => shipment.EstimatedDeliveryAt).HasColumnName("estimated_delivery_at").HasColumnType("datetime2");
            builder.Property(shipment => shipment.HandedOverAt).HasColumnName("handed_over_at").HasColumnType("datetime2");
            builder.Property(shipment => shipment.DeliveredAt).HasColumnName("delivered_at").HasColumnType("datetime2");
            builder.Property(shipment => shipment.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(shipment => shipment.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(shipment => shipment.Order).WithMany(order => order.Shipments).HasForeignKey(shipment => shipment.OrderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(shipment => shipment.OrderId).HasDatabaseName("ix_shipments_order_id");
            builder.HasIndex(shipment => shipment.TrackingCode).IsUnique().HasFilter("[tracking_code] IS NOT NULL").HasDatabaseName("ux_shipments_tracking_code");
        }
    }
}
