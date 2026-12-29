using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Application.Lending.Dtos;
using AssetFlow.Application.Lending.Ports;
using AssetFlow.Application.Notifications;
using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Application.Reservations.Ports;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Lending;
using AssetFlow.Domain.Notifications;
using AssetFlow.Domain.Reservations;

namespace AssetFlow.Application.Lending.UseCases;

/// <summary>
/// Crée un prêt. Il peut honorer une réservation (RES-06) ; sinon il ne doit pas chevaucher une réservation active (RES-05).
/// </summary>
public sealed class LendAssetUseCase(
    IAssetRepository assets,
    ILoanRepository loans,
    IReservationRepository reservations,
    IMemberQueries members,
    INotificationRepository notifications,
    ILoanQueries loanQueries,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public sealed record Command(Guid AssetId, Guid BorrowerId, DateTimeOffset? DueAt, Guid? ReservationId = null);

    public async Task<LoanDto> ExecuteAsync(CurrentUser currentUser, Command command, CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        var organizationId = currentUser.OrganizationId;
        var loanId = Guid.CreateVersion7();
        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        await unitOfWork.ExecuteAsync(async ct =>
        {
            // Le verrou sur l'actif sérialise les prêts concurrents : le second lit le premier après son commit (CA-01).
            var asset = await assets.GetForUpdateAsync(organizationId, command.AssetId, ct)
                ?? throw new NotFoundException("Actif introuvable.");

            if (!await members.ExistsAsync(organizationId, command.BorrowerId, ct))
            {
                throw new NotFoundException("Collaborateur introuvable.");
            }

            var openLoan = await loans.FindOpenForAssetAsync(organizationId, asset.Id, ct);
            LendingPolicy.EnsureCanLend(asset, openLoan);

            var activeReservations = await reservations.ListActiveForAssetAsync(organizationId, asset.Id, today, ct);
            var honoured = ResolveHonouredReservation(command, activeReservations);

            // Sans échéance, le prêt couvre tout l'avenir : il entre en conflit avec toute réservation à venir.
            var loanEnd = command.DueAt is { } due ? DateOnly.FromDateTime(due.Date) : DateOnly.MaxValue;
            ReservationPolicy.EnsureLoanDoesNotConflict(
                activeReservations.Where(reservation => honoured is null || reservation.Id != honoured.Id),
                today,
                today,
                loanEnd);

            var loan = Loan.Start(
                loanId,
                organizationId,
                asset.Id,
                command.BorrowerId,
                currentUser.UserId,
                command.DueAt,
                now);

            await loans.AddAsync(loan, ct);
            honoured?.Fulfill(loanId, today);

            await notifications.AddAsync(
                Notification.Create(
                    Guid.CreateVersion7(),
                    organizationId,
                    command.BorrowerId,
                    NotificationKind.LoanStarted,
                    NotificationMessages.LoanStarted(
                        asset.InventoryCode.Value,
                        asset.Name.Value,
                        command.DueAt is { } dueAt ? DateOnly.FromDateTime(dueAt.Date) : null),
                    $"loan-started:{loanId}",
                    now),
                ct);
        }, cancellationToken);

        return await loanQueries.GetAsync(organizationId, loanId, clock.UtcNow, cancellationToken)
            ?? throw new NotFoundException("Emprunt introuvable.");
    }

    private static Reservation? ResolveHonouredReservation(Command command, IReadOnlyList<Reservation> activeReservations)
    {
        if (command.ReservationId is not { } reservationId)
        {
            return null;
        }

        var honoured = activeReservations.FirstOrDefault(reservation => reservation.Id == reservationId)
            ?? throw new NotFoundException("Réservation introuvable pour cet actif.");

        return honoured.BorrowerId == command.BorrowerId
            ? honoured
            : throw new ConflictException("RESERVATION_BORROWER_MISMATCH", "Cette réservation concerne un autre collaborateur.");
    }
}
