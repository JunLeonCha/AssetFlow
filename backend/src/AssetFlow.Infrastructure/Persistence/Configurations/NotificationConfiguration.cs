using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(notification => notification.Id);

        builder.HasOne<Membership>()
            .WithMany()
            .HasForeignKey(notification => new { notification.OrganizationId, notification.RecipientId })
            .HasPrincipalKey(membership => new { membership.OrganizationId, membership.UserId })
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(notification => notification.Kind)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(notification => notification.Message).HasMaxLength(Notification.MaxMessageLength);
        builder.Property(notification => notification.DedupeKey).HasMaxLength(Notification.MaxDedupeKeyLength);

        // Clé de déduplication : rend la génération périodique idempotente (INSERT ... ON CONFLICT DO NOTHING).
        builder.HasIndex(notification => notification.DedupeKey)
            .IsUnique()
            .HasDatabaseName("ux_notifications_dedupe_key");

        builder.HasIndex(notification => new { notification.OrganizationId, notification.RecipientId, notification.ReadAt, notification.CreatedAt })
            .HasDatabaseName("ix_notifications_recipient_read_created");

        builder.Property(notification => notification.CreatedAt);
        builder.Property(notification => notification.ReadAt);
    }
}
