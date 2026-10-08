using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class ShipmentStatusHistoryConfiguration : IEntityTypeConfiguration<ShipmentStatusHistory>
    {
        public void Configure(EntityTypeBuilder<ShipmentStatusHistory> builder)
        {
            builder.ToTable("shipment_status_history");
            builder.HasKey(history => history.Id);
            builder.Property(history => history.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(history => history.ShipmentId).HasColumnName("shipment_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(history => history.ProviderStatus).HasColumnName("provider_status").HasMaxLength(100).IsUnicode(false).IsRequired();
            builder.Property(history => history.InternalStatus).HasColumnName("internal_status").HasConversion(status => status.ToString().ToUpperInvariant(), value => Enum.Parse<ShipmentStatus>(value, true)).HasMaxLength(30).IsUnicode(false).IsRequired();
            builder.Property(history => history.Description).HasColumnName("description").HasColumnType("nvarchar(max)");
            builder.Property(history => history.OccurredAt).HasColumnName("occurred_at").HasColumnType("datetime2").IsRequired();
            builder.Property(history => history.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(history => history.Shipment).WithMany(shipment => shipment.StatusHistories).HasForeignKey(history => history.ShipmentId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(history => new { history.ShipmentId, history.OccurredAt }).HasDatabaseName("ix_shipment_status_history_shipment_id_occurred_at");
        }
    }
}
