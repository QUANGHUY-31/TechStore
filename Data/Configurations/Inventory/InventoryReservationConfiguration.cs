using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class InventoryReservationConfiguration : IEntityTypeConfiguration<InventoryReservation>
    {
        public void Configure(EntityTypeBuilder<InventoryReservation> builder)
        {
            builder.ToTable("inventory_reservations", table => table.HasCheckConstraint("ck_inventory_reservations_quantity", "[quantity] > 0"));
            builder.HasKey(reservation => reservation.Id);
            builder.Property(reservation => reservation.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(reservation => reservation.OrderId).HasColumnName("order_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(reservation => reservation.OrderItemId).HasColumnName("order_item_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(reservation => reservation.VariantId).HasColumnName("variant_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(reservation => reservation.Quantity).HasColumnName("quantity").IsRequired();
            builder.Property(reservation => reservation.Status).HasColumnName("status").HasConversion(status => status.ToString().ToUpperInvariant(), value => Enum.Parse<ReservationStatus>(value, true)).HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(reservation => reservation.ExpiresAt).HasColumnName("expires_at").HasColumnType("datetime2");
            builder.Property(reservation => reservation.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.Property(reservation => reservation.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(reservation => reservation.Order).WithMany(order => order.InventoryReservations).HasForeignKey(reservation => reservation.OrderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(reservation => reservation.OrderItem).WithMany(item => item.InventoryReservations).HasForeignKey(reservation => reservation.OrderItemId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(reservation => reservation.Variant).WithMany(variant => variant.InventoryReservations).HasForeignKey(reservation => reservation.VariantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(reservation => reservation.OrderId).HasDatabaseName("ix_inventory_reservations_order_id");
            builder.HasIndex(reservation => new { reservation.VariantId, reservation.Status }).HasDatabaseName("ix_inventory_reservations_variant_id_status");
        }
    }
}
