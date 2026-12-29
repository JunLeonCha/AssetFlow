using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Application.Notifications;
using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Application.Reservations.Dtos;
using AssetFlow.Application.Reservations.Ports;
using AssetFlow.Domain.Common;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Notifications;
using AssetFlow.Domain.Reservations;

namespace AssetFlow.Application.Reservations.UseCases;

/// <summary>Réserve un actif pour un collaborateur sur une période à venir (RES-01, RES-02, RES-03).</summary>
public sealed class CreateReservationUseCase(
    IAssetRepository assets,
    IMemberQueries members,
    IReservationRepository reservations,
    INotificationRepository notifications,
    IReservationQueries queries,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public sealed record Command(Guid AssetId, Guid BorrowerId, DateOnly StartsOn, DateOnly EndsOn);

    public async Task<ReservationDto> ExecuteAsync(CurrentUser currentUser, Command command, CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        var organizationId = currentUser.OrganizationId;
        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var period = ReservationPeriod.Create(command.StartsOn, command.EndsOn, today);
        var reservationId = Guid.CreateVersion7();

        await unitOfWork.ExecuteAsync(async ct =>
        {
            // Le verrou sur l'actif sérialise les réservations concurrentes ; la contrainte d'exclusion reste le filet final.
            var asset = await assets.GetForUpdateAsync(organizationId, command.AssetId, ct)
                ?? throw new NotFoundException("Actif introuvable.");
            if (asset.IsArchived)
            {
                throw new BusinessRuleViolationException("ASSET_ARCHIVED", "Un actif archivé ne peut pas être réservé.");
            }

            if (!await members.ExistsAsync(organizationId, command.BorrowerId, ct))
            {
                throw new NotFoundException("Collaborateur introuvable.");
            }

            var existing = await reservations.ListActiveForAssetAsync(organizationId, asset.Id, today, ct);
            ReservationPolicy.EnsureNoOverlap(existing, today, period);

            await reservations.AddAsync(
                Reservation.Create(reservationId, organizationId, asset.Id, command.BorrowerId, currentUser.UserId, period, now),
                ct);

            await notifications.AddAsync(
                Notification.Create(
                    Guid.CreateVersion7(),
                    organizationId,
                    command.BorrowerId,
                    NotificationKind.ReservationCreated,
                    NotificationMessages.ReservationCreated(
                        asset.InventoryCode.Value,
                        asset.Name.Value,
                        period.StartsOn,
                        period.EndsOn),
                    $"reservation-created:{reservationId}",
                    now),
                ct);
        }, cancellationToken);

        return await queries.GetAsync(organizationId, reservationId, today, cancellationToken)
            ?? throw new NotFoundException("Réservation introuvable.");
    }
}
