using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Notifications.Dtos;
using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Queries;

internal sealed class NotificationQueries(AppDbContext db) : INotificationQueries
{
    public async Task<PagedResult<NotificationDto>> ListAsync(
        Guid organizationId,
        Guid recipientId,
        bool unreadOnly,
        PageQuery page,
        CancellationToken cancellationToken)
    {
        var notifications = db.Notifications.AsNoTracking()
            .Where(notification => notification.OrganizationId == organizationId && notification.RecipientId == recipientId);

        if (unreadOnly)
        {
            notifications = notifications.Where(notification => notification.ReadAt == null);
        }

        var total = await notifications.CountAsync(cancellationToken);
        var rows = await notifications
            .OrderByDescending(notification => notification.CreatedAt)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificationDto>(rows.Select(ToDto).ToList(), page.Page, page.PageSize, total);
    }

    public Task<int> CountUnreadAsync(Guid organizationId, Guid recipientId, CancellationToken cancellationToken) =>
        db.Notifications.CountAsync(
            notification => notification.OrganizationId == organizationId
                && notification.RecipientId == recipientId
                && notification.ReadAt == null,
            cancellationToken);

    private static NotificationDto ToDto(Notification notification) =>
        new(notification.Id, notification.Kind, notification.Message, notification.CreatedAt, notification.ReadAt);
}
