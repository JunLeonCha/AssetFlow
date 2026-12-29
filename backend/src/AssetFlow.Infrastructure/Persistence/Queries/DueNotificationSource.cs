using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Queries;

/// <summary>
/// Faits pour les rappels périodiques. L'échéance est lue en UTC : pour un fuseau situé à l'ouest de l'UTC,
/// la date peut différer d'un jour de la date saisie. Limite documentée dans le README.
/// </summary>
internal sealed class DueNotificationSource(AppDbContext db) : IDueNotificationSource
{
    public async Task<IReadOnlyList<OverdueLoanFact>> ListOverdueLoansAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var overdue = await db.Loans.AsNoTracking()
            .Where(loan => loan.ReturnedAt == null && loan.DueAt != null && loan.DueAt < now)
            .ToListAsync(cancellationToken);
        if (overdue.Count == 0)
        {
            return [];
        }

        var assetIds = overdue.Select(loan => loan.AssetId).Distinct().ToArray();
        var borrowerIds = overdue.Select(loan => loan.BorrowerId).Distinct().ToArray();
        var organizationIds = overdue.Select(loan => loan.OrganizationId).Distinct().ToArray();

        var assets = await db.Assets.AsNoTracking()
            .Where(asset => assetIds.Contains(asset.Id))
            .ToDictionaryAsync(asset => asset.Id, cancellationToken);
        var borrowers = await db.Users.AsNoTracking()
            .Where(user => borrowerIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, cancellationToken);
        var managers = await db.Memberships.AsNoTracking()
            .Where(membership => organizationIds.Contains(membership.OrganizationId) && membership.Role != Role.Member)
            .ToListAsync(cancellationToken);

        return overdue.Select(loan =>
        {
            var asset = assets[loan.AssetId];
            return new OverdueLoanFact(
                loan.OrganizationId,
                loan.Id,
                loan.BorrowerId,
                borrowers[loan.BorrowerId].DisplayName.Value,
                asset.InventoryCode.Value,
                asset.Name.Value,
                DateOnly.FromDateTime(loan.DueAt!.Value.UtcDateTime),
                managers
                    .Where(manager => manager.OrganizationId == loan.OrganizationId)
                    .Select(manager => manager.UserId)
                    .ToList());
        }).ToList();
    }

    public async Task<IReadOnlyList<StartingReservationFact>> ListReservationsStartingOnAsync(
        DateOnly day,
        CancellationToken cancellationToken)
    {
        var starting = await db.Reservations.AsNoTracking()
            .Where(reservation => reservation.StartsOn == day && reservation.CancelledAt == null && reservation.FulfilledByLoanId == null)
            .ToListAsync(cancellationToken);
        if (starting.Count == 0)
        {
            return [];
        }

        var assetIds = starting.Select(reservation => reservation.AssetId).Distinct().ToArray();
        var assets = await db.Assets.AsNoTracking()
            .Where(asset => assetIds.Contains(asset.Id))
            .ToDictionaryAsync(asset => asset.Id, cancellationToken);

        return starting.Select(reservation =>
        {
            var asset = assets[reservation.AssetId];
            return new StartingReservationFact(
                reservation.OrganizationId,
                reservation.Id,
                reservation.BorrowerId,
                asset.InventoryCode.Value,
                asset.Name.Value,
                reservation.EndsOn);
        }).ToList();
    }
}
