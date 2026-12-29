using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Notifications.Dtos;
using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Application.Reservations.Dtos;
using AssetFlow.Application.Reservations.Ports;
using AssetFlow.Domain.Notifications;
using AssetFlow.Domain.Reservations;

namespace AssetFlow.Application.Tests.Support;

public sealed class FakeReservationRepository(FakeStore store) : IReservationRepository
{
    public Task<Reservation?> GetAsync(Guid organizationId, Guid reservationId, CancellationToken cancellationToken)
    {
        var reservation = store.Reservations.GetValueOrDefault(reservationId);
        return Task.FromResult<Reservation?>(reservation is not null && reservation.OrganizationId == organizationId ? reservation : null);
    }

    public Task<IReadOnlyList<Reservation>> ListActiveForAssetAsync(
        Guid organizationId,
        Guid assetId,
        DateOnly today,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Reservation>>(store.Reservations.Values
            .Where(reservation => reservation.OrganizationId == organizationId
                && reservation.AssetId == assetId
                && reservation.CancelledAt is null
                && reservation.EndsOn >= today)
            .OrderBy(reservation => reservation.StartsOn)
            .ToList());

    public Task AddAsync(Reservation reservation, CancellationToken cancellationToken)
    {
        store.Reservations[reservation.Id] = reservation;
        return Task.CompletedTask;
    }
}

public sealed class FakeReservationQueries(FakeStore store) : IReservationQueries
{
    public Task<ReservationDto?> GetAsync(Guid organizationId, Guid reservationId, DateOnly today, CancellationToken cancellationToken)
    {
        var reservation = store.Reservations.GetValueOrDefault(reservationId);
        return Task.FromResult<ReservationDto?>(
            reservation is null || reservation.OrganizationId != organizationId ? null : ToDto(reservation, today));
    }

    public Task<PagedResult<ReservationDto>> ListAsync(
        Guid organizationId,
        ReservationFilter filter,
        PageQuery page,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var matching = store.Reservations.Values
            .Where(reservation => reservation.OrganizationId == organizationId)
            .Where(reservation => filter.AssetId is null || reservation.AssetId == filter.AssetId)
            .Where(reservation => filter.BorrowerId is null || reservation.BorrowerId == filter.BorrowerId)
            .Where(reservation => Matches(filter.Status, reservation, today))
            .OrderBy(reservation => reservation.StartsOn)
            .Select(reservation => ToDto(reservation, today))
            .ToList();

        var items = matching.Skip(page.Skip).Take(page.PageSize).ToList();
        return Task.FromResult(new PagedResult<ReservationDto>(items, page.Page, page.PageSize, matching.Count));
    }

    private ReservationDto ToDto(Reservation reservation, DateOnly today)
    {
        var asset = store.Assets[reservation.AssetId];
        var borrower = store.Users[reservation.BorrowerId];

        return new ReservationDto(
            reservation.Id,
            reservation.AssetId,
            asset.InventoryCode.Value,
            asset.Name.Value,
            reservation.BorrowerId,
            borrower.DisplayName.Value,
            reservation.StartsOn,
            reservation.EndsOn,
            reservation.CreatedAt,
            reservation.CancelledAt,
            reservation.FulfilledByLoanId,
            reservation.StatusAt(today));
    }

    private static bool Matches(ReservationStatusFilter status, Reservation reservation, DateOnly today) => status switch
    {
        ReservationStatusFilter.Active => reservation.StatusAt(today) == ReservationStatus.Active,
        ReservationStatusFilter.Expired => reservation.StatusAt(today) == ReservationStatus.Expired,
        ReservationStatusFilter.Fulfilled => reservation.StatusAt(today) == ReservationStatus.Fulfilled,
        ReservationStatusFilter.Cancelled => reservation.StatusAt(today) == ReservationStatus.Cancelled,
        _ => true,
    };
}

public sealed class FakeNotificationRepository(FakeStore store) : INotificationRepository
{
    public Task AddAsync(Notification notification, CancellationToken cancellationToken)
    {
        store.Notifications.Add(notification);
        return Task.CompletedTask;
    }

    public Task<bool> TryAddAsync(Notification notification, CancellationToken cancellationToken)
    {
        if (store.Notifications.Any(existing => existing.DedupeKey == notification.DedupeKey))
        {
            return Task.FromResult(false);
        }

        store.Notifications.Add(notification);
        return Task.FromResult(true);
    }

    public Task<Notification?> FindForRecipientAsync(
        Guid organizationId,
        Guid recipientId,
        Guid notificationId,
        CancellationToken cancellationToken) =>
        Task.FromResult(store.Notifications.FirstOrDefault(notification =>
            notification.Id == notificationId
            && notification.OrganizationId == organizationId
            && notification.RecipientId == recipientId));

    public Task MarkAllReadAsync(Guid organizationId, Guid recipientId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var notification in store.Notifications.Where(notification =>
                     notification.OrganizationId == organizationId && notification.RecipientId == recipientId && !notification.IsRead))
        {
            notification.MarkRead(now);
        }

        return Task.CompletedTask;
    }
}

public sealed class FakeNotificationQueries(FakeStore store) : INotificationQueries
{
    public Task<PagedResult<NotificationDto>> ListAsync(
        Guid organizationId,
        Guid recipientId,
        bool unreadOnly,
        PageQuery page,
        CancellationToken cancellationToken)
    {
        var matching = store.Notifications
            .Where(notification => notification.OrganizationId == organizationId && notification.RecipientId == recipientId)
            .Where(notification => !unreadOnly || !notification.IsRead)
            .OrderByDescending(notification => notification.CreatedAt)
            .Select(notification => new NotificationDto(notification.Id, notification.Kind, notification.Message, notification.CreatedAt, notification.ReadAt))
            .ToList();

        var items = matching.Skip(page.Skip).Take(page.PageSize).ToList();
        return Task.FromResult(new PagedResult<NotificationDto>(items, page.Page, page.PageSize, matching.Count));
    }

    public Task<int> CountUnreadAsync(Guid organizationId, Guid recipientId, CancellationToken cancellationToken) =>
        Task.FromResult(store.Notifications.Count(notification =>
            notification.OrganizationId == organizationId && notification.RecipientId == recipientId && !notification.IsRead));
}

/// <summary>Source des rappels contrôlée par le test : elle renvoie exactement les faits qu'on lui donne.</summary>
public sealed class FakeDueNotificationSource : IDueNotificationSource
{
    public List<OverdueLoanFact> OverdueLoans { get; } = [];

    public List<StartingReservationFact> StartingReservations { get; } = [];

    public Task<IReadOnlyList<OverdueLoanFact>> ListOverdueLoansAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<OverdueLoanFact>>(OverdueLoans);

    public Task<IReadOnlyList<StartingReservationFact>> ListReservationsStartingOnAsync(DateOnly day, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<StartingReservationFact>>(StartingReservations);
}

public sealed class FakeQrRenderer : IQrCodeRenderer
{
    public string RenderSvg(string content) => $"<svg data-content=\"{content}\"></svg>";
}
