using AssetFlow.Application.Reservations.Ports;
using AssetFlow.Domain.Reservations;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Repositories;

internal sealed class ReservationRepository(AppDbContext db) : IReservationRepository
{
    public Task<Reservation?> GetAsync(Guid organizationId, Guid reservationId, CancellationToken cancellationToken) =>
        db.Reservations.FirstOrDefaultAsync(
            reservation => reservation.OrganizationId == organizationId && reservation.Id == reservationId,
            cancellationToken);

    public async Task<IReadOnlyList<Reservation>> ListActiveForAssetAsync(
        Guid organizationId,
        Guid assetId,
        DateOnly today,
        CancellationToken cancellationToken) =>
        await db.Reservations
            .Where(reservation =>
                reservation.OrganizationId == organizationId
                && reservation.AssetId == assetId
                && reservation.CancelledAt == null
                && reservation.EndsOn >= today)
            .OrderBy(reservation => reservation.StartsOn)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Reservation reservation, CancellationToken cancellationToken)
    {
        await db.Reservations.AddAsync(reservation, cancellationToken);
    }
}
