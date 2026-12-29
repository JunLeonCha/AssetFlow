using AssetFlow.Domain.Reservations;

namespace AssetFlow.Application.Reservations.Ports;

public interface IReservationRepository
{
    /// <summary>Réservation suivie pour modification (annulation). Doit être appelée dans une transaction.</summary>
    Task<Reservation?> GetAsync(Guid organizationId, Guid reservationId, CancellationToken cancellationToken);

    /// <summary>
    /// Réservations non annulées de l'actif qui ne sont pas encore terminées. Le domaine filtre ensuite celles qui
    /// sont réellement actives (non honorées).
    /// </summary>
    Task<IReadOnlyList<Reservation>> ListActiveForAssetAsync(
        Guid organizationId,
        Guid assetId,
        DateOnly today,
        CancellationToken cancellationToken);

    Task AddAsync(Reservation reservation, CancellationToken cancellationToken);
}
