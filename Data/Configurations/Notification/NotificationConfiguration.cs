using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Entities.Notification;

namespace TechStoreWebApi.Data.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("notifications");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.EventKey).HasMaxLength(160).IsRequired();
        b.HasIndex(x => x.EventKey).IsUnique();
        b.Property(x => x.Type).HasMaxLength(60).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Body).HasMaxLength(1000).IsRequired();
        b.Property(x => x.EntityType).HasMaxLength(40).IsRequired();
        b.HasIndex(x => new { x.CreatedAt, x.Id });
    }
}

public sealed class NotificationRecipientConfiguration : IEntityTypeConfiguration<NotificationRecipient>
{
    public void Configure(EntityTypeBuilder<NotificationRecipient> b)
    {
        b.ToTable("notification_recipients");
        b.HasKey(x => new { x.NotificationId, x.UserId });
        b.HasOne(x => x.Notification).WithMany(x => x.Recipients)
            .HasForeignKey(x => x.NotificationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.UserId, x.ReadAt });
        b.HasIndex(x => x.NextAttemptAt).HasFilter("[SentAt] IS NULL");
    }
}
