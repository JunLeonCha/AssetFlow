using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Notifications.Dtos;
using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Domain.Notifications;

namespace AssetFlow.Application.Notifications.UseCases;

/// <summary>Notifications de l'utilisateur connecté. Chacun ne lit que les siennes.</summary>
public sealed class ListNotificationsUseCase(INotificationQueries queries)
{
    public Task<PagedResult<NotificationDto>> ExecuteAsync(
        CurrentUser currentUser,
        bool unreadOnly,
        PageQuery page,
        CancellationToken cancellationToken) =>
        queries.ListAsync(currentUser.OrganizationId, currentUser.UserId, unreadOnly, page, cancellationToken);
}

public sealed class CountUnreadNotificationsUseCase(INotificationQueries queries)
{
    public Task<int> ExecuteAsync(CurrentUser currentUser, CancellationToken cancellationToken) =>
        queries.CountUnreadAsync(currentUser.OrganizationId, currentUser.UserId, cancellationToken);
}

public sealed class MarkNotificationReadUseCase(
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task ExecuteAsync(CurrentUser currentUser, Guid notificationId, CancellationToken cancellationToken)
    {
        await unitOfWork.ExecuteAsync(async ct =>
        {
            var notification = await notifications.FindForRecipientAsync(
                    currentUser.OrganizationId,
                    currentUser.UserId,
                    notificationId,
                    ct)
                ?? throw new NotFoundException("Notification introuvable.");

            notification.MarkRead(clock.UtcNow);
        }, cancellationToken);
    }
}

public sealed class MarkAllNotificationsReadUseCase(INotificationRepository notifications, IClock clock)
{
    public Task ExecuteAsync(CurrentUser currentUser, CancellationToken cancellationToken) =>
        notifications.MarkAllReadAsync(currentUser.OrganizationId, currentUser.UserId, clock.UtcNow, cancellationToken);
}

/// <summary>
/// Rappels générés périodiquement : retards et réservations qui démarrent. Idempotent grâce à la clé de déduplication :
/// relancer le traitement ou exécuter deux instances ne crée jamais deux fois la même notification.
/// </summary>
public sealed class GenerateDueNotificationsUseCase(
    IDueNotificationSource source,
    INotificationRepository notifications,
    IClock clock)
{
    public async Task<int> ExecuteAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var created = 0;

        foreach (var loan in await source.ListOverdueLoansAsync(now, cancellationToken))
        {
            foreach (var recipientId in loan.ManagerIds.Append(loan.BorrowerId).Distinct())
            {
                var message = recipientId == loan.BorrowerId
                    ? NotificationMessages.LoanOverdueForBorrower(loan.AssetCode, loan.AssetName, loan.DueOn)
                    : NotificationMessages.LoanOverdueForManager(loan.BorrowerName, loan.AssetCode, loan.AssetName, loan.DueOn);

                var notification = Notification.Create(
                    Guid.CreateVersion7(),
                    loan.OrganizationId,
                    recipientId,
                    NotificationKind.LoanOverdue,
                    message,
                    $"loan-overdue:{loan.LoanId}:{recipientId}",
                    now);

                if (await notifications.TryAddAsync(notification, cancellationToken))
                {
                    created++;
                }
            }
        }

        foreach (var reservation in await source.ListReservationsStartingOnAsync(today, cancellationToken))
        {
            var notification = Notification.Create(
                Guid.CreateVersion7(),
                reservation.OrganizationId,
                reservation.BorrowerId,
                NotificationKind.ReservationStarting,
                NotificationMessages.ReservationStarting(reservation.AssetCode, reservation.AssetName, reservation.EndsOn),
                $"reservation-starting:{reservation.ReservationId}",
                now);

            if (await notifications.TryAddAsync(notification, cancellationToken))
            {
                created++;
            }
        }

        return created;
    }
}
