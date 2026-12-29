using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Notifications.Dtos;

namespace AssetFlow.Application.Notifications.Ports;

public interface INotificationQueries
{
    Task<PagedResult<NotificationDto>> ListAsync(
        Guid organizationId,
        Guid recipientId,
        bool unreadOnly,
        PageQuery page,
        CancellationToken cancellationToken);

    Task<int> CountUnreadAsync(Guid organizationId, Guid recipientId, CancellationToken cancellationToken);
}
