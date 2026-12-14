using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Return;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Data.Configurations
{
    public class ReturnConfiguration : IEntityTypeConfiguration<Return>
    {
        public void Configure(EntityTypeBuilder<Return> builder)
        {
            builder.ToTable("returns");
            builder.HasKey(returnRequest => returnRequest.Id);
            builder.Property(returnRequest => returnRequest.Id).HasColumnName("id").HasColumnType("uniqueidentifier").ValueGeneratedNever();
            builder.Property(returnRequest => returnRequest.OrderId).HasColumnName("order_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(returnRequest => returnRequest.RequestedByUserId).HasColumnName("requested_by_user_id").HasColumnType("uniqueidentifier").IsRequired();
            builder.Property(returnRequest => returnRequest.Status).HasColumnName("status").HasConversion(status => status.ToString().ToUpperInvariant(), value => Enum.Parse<ReturnStatus>(value, true)).HasMaxLength(20).IsUnicode(false).IsRequired();
            builder.Property(returnRequest => returnRequest.Reason).HasColumnName("reason").HasColumnType("nvarchar(max)").IsRequired();
            builder.Property(returnRequest => returnRequest.RejectionReason).HasColumnName("rejection_reason").HasColumnType("nvarchar(max)");
            builder.Property(returnRequest => returnRequest.ApprovedByUserId).HasColumnName("approved_by_user_id").HasColumnType("uniqueidentifier");
            builder.Property(returnRequest => returnRequest.RequestedAt).HasColumnName("requested_at").HasColumnType("datetime2").IsRequired();
            builder.Property(returnRequest => returnRequest.ApprovedAt).HasColumnName("approved_at").HasColumnType("datetime2");
            builder.Property(returnRequest => returnRequest.ReceivedAt).HasColumnName("received_at").HasColumnType("datetime2");
            builder.Property(returnRequest => returnRequest.CompletedAt).HasColumnName("completed_at").HasColumnType("datetime2");
            builder.HasOne(returnRequest => returnRequest.Order).WithMany(order => order.Returns).HasForeignKey(returnRequest => returnRequest.OrderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(returnRequest => returnRequest.RequestedByUser).WithMany(user => user.RequestedReturns).HasForeignKey(returnRequest => returnRequest.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(returnRequest => returnRequest.ApprovedByUser).WithMany(user => user.ApprovedReturns).HasForeignKey(returnRequest => returnRequest.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(returnRequest => returnRequest.OrderId).HasDatabaseName("ix_returns_order_id");
            builder.HasIndex(returnRequest => returnRequest.Status).HasDatabaseName("ix_returns_status");
        }
    }
}
