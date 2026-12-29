using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Application.Notifications;
using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Application.Reservations.Dtos;
using AssetFlow.Application.Reservations.Ports;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Notifications;

namespace AssetFlow.Application.Reservations.UseCases;

/// <summary>Annule une réservation active. L'historique est conservé (RES-04) et le collaborateur est prévenu.</summary>
public sealed class CancelReservationUseCase(
    IReservationRepository reservations,
    IAssetRepository assets,
    INotificationRepository notifications,
    IReservationQueries queries,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<ReservationDto> ExecuteAsync(CurrentUser currentUser, Guid reservationId, CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        var organizationId = currentUser.OrganizationId;
        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        await unitOfWork.ExecuteAsync(async ct =>
        {
            var reservation = await reservations.GetAsync(organizationId, reservationId, ct)
                ?? throw new NotFoundException("Réservation introuvable.");
            var asset = await assets.GetAsync(organizationId, reservation.AssetId, ct)
                ?? throw new NotFoundException("Actif introuvable.");

            reservation.Cancel(now, today);

            await notifications.AddAsync(
                Notification.Create(
                    Guid.CreateVersion7(),
                    organizationId,
                    reservation.BorrowerId,
                    NotificationKind.ReservationCancelled,
                    NotificationMessages.ReservationCancelled(
                        asset.InventoryCode.Value,
                        asset.Name.Value,
                        reservation.StartsOn,
                        reservation.EndsOn),
                    $"reservation-cancelled:{reservationId}",
                    now),
                ct);
        }, cancellationToken);

        return await queries.GetAsync(organizationId, reservationId, today, cancellationToken)
            ?? throw new NotFoundException("Réservation introuvable.");
    }
}
