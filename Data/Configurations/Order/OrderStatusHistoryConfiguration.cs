using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
    {
        public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
        {
            builder.ToTable("order_status_history");
            builder.HasKey(history => history.Id);
            builder.Property(history => history.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(history => history.OrderId).HasColumnName("order_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(history => history.FromStatus).HasColumnName("from_status").HasConversion(status => status.HasValue ? status.Value.ToString().ToUpperInvariant() : null, value => string.IsNullOrWhiteSpace(value) ? null : Enum.Parse<OrderStatus>(value, true)).HasMaxLength(30).IsUnicode(false);
            builder.Property(history => history.ToStatus).HasColumnName("to_status").HasConversion(status => status.ToString().ToUpperInvariant(), value => Enum.Parse<OrderStatus>(value, true)).HasMaxLength(30).IsUnicode(false).IsRequired();
            builder.Property(history => history.ChangedByUserId).HasColumnName("changed_by_user_id").HasColumnType("uniqueidentifier");
            builder.Property(history => history.Source).HasColumnName("source").HasMaxLength(50).IsUnicode(false).IsRequired();
            builder.Property(history => history.Note).HasColumnName("note").HasColumnType("nvarchar(max)");
            builder.Property(history => history.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2").IsRequired();
            builder.HasOne(history => history.Order).WithMany(order => order.StatusHistories).HasForeignKey(history => history.OrderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(history => history.ChangedByUser).WithMany(user => user.OrderStatusChanges).HasForeignKey(history => history.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(history => new { history.OrderId, history.CreatedAt }).HasDatabaseName("ix_order_status_history_order_id_created_at");
        }
    }
}
