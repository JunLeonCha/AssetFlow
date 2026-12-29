using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Repositories;

internal sealed class NotificationRepository(AppDbContext db) : INotificationRepository
{
    public async Task AddAsync(Notification notification, CancellationToken cancellationToken)
    {
        await db.Notifications.AddAsync(notification, cancellationToken);
    }

    /// <summary>
    /// SQL explicite : la base tranche les insertions concurrentes sur la clé de déduplication, sans erreur à gérer.
    /// </summary>
    public async Task<bool> TryAddAsync(Notification notification, CancellationToken cancellationToken)
    {
        var kind = notification.Kind.ToString();
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO notifications (id, organization_id, recipient_id, kind, message, dedupe_key, created_at)
            VALUES ({notification.Id}, {notification.OrganizationId}, {notification.RecipientId}, {kind},
                    {notification.Message}, {notification.DedupeKey}, {notification.CreatedAt})
            ON CONFLICT (dedupe_key) DO NOTHING
            """, cancellationToken);

        return inserted > 0;
    }

    public Task<Notification?> FindForRecipientAsync(
        Guid organizationId,
        Guid recipientId,
        Guid notificationId,
        CancellationToken cancellationToken) =>
        db.Notifications.FirstOrDefaultAsync(
            notification => notification.OrganizationId == organizationId
                && notification.RecipientId == recipientId
                && notification.Id == notificationId,
            cancellationToken);

    public async Task MarkAllReadAsync(Guid organizationId, Guid recipientId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await db.Notifications
            .Where(notification => notification.OrganizationId == organizationId
                && notification.RecipientId == recipientId
                && notification.ReadAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(notification => notification.ReadAt, (DateTimeOffset?)now), cancellationToken);
    }
}
