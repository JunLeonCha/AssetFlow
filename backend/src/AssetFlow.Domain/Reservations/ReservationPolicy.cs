using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Reservations;

/// <summary>Règles qui relient un actif à ses réservations. Les appelants verrouillent l'actif avant de les évaluer.</summary>
public static class ReservationPolicy
{
    /// <summary>RES-02 : deux réservations actives d'un même actif ne se chevauchent pas.</summary>
    public static void EnsureNoOverlap(IEnumerable<Reservation> reservations, DateOnly today, ReservationPeriod period) =>
        EnsureNoActiveOverlap(
            reservations,
            today,
            period.StartsOn,
            period.EndsOn,
            "Cet actif est déjà réservé sur cette période.");

    /// <summary>RES-05 : un prêt ne couvre pas une réservation active qu'il n'honore pas.</summary>
    public static void EnsureLoanDoesNotConflict(IEnumerable<Reservation> reservations, DateOnly today, DateOnly loanFrom, DateOnly loanTo) =>
        EnsureNoActiveOverlap(
            reservations,
            today,
            loanFrom,
            loanTo,
            "L'actif est réservé pendant cette période. Choisissez une échéance plus proche ou honorez la réservation.");

    /// <summary>Un actif ayant une réservation active ou à venir ne peut pas être archivé.</summary>
    public static void EnsureAssetCanBeArchived(IEnumerable<Reservation> reservations, DateOnly today)
    {
        if (reservations.Any(reservation => reservation.StatusAt(today) == ReservationStatus.Active))
        {
            throw new BusinessRuleViolationException(
                "ASSET_HAS_RESERVATIONS",
                "Un actif ayant une réservation en cours ou à venir ne peut pas être archivé.");
        }
    }

    private static void EnsureNoActiveOverlap(
        IEnumerable<Reservation> reservations,
        DateOnly today,
        DateOnly from,
        DateOnly to,
        string message)
    {
        var conflict = reservations.Any(reservation =>
            reservation.StatusAt(today) == ReservationStatus.Active && reservation.OverlapsWith(from, to));

        if (conflict)
        {
            throw new BusinessRuleViolationException("RESERVATION_CONFLICT", message);
        }
    }
}
