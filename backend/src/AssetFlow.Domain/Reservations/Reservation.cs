using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Reservations;

/// <summary>
/// Réservation d'un actif pour une période à venir. L'annulation et le prêt qui l'honore ne l'effacent pas :
/// l'historique reste consultable (RES-04).
/// </summary>
public sealed class Reservation : Entity
{
    private Reservation()
    {
    }

    private Reservation(
        Guid id,
        Guid organizationId,
        Guid assetId,
        Guid borrowerId,
        Guid createdById,
        ReservationPeriod period,
        DateTimeOffset createdAt) : base(id)
    {
        OrganizationId = organizationId;
        AssetId = assetId;
        BorrowerId = borrowerId;
        CreatedById = createdById;
        StartsOn = period.StartsOn;
        EndsOn = period.EndsOn;
        CreatedAt = createdAt;
    }

    public Guid OrganizationId { get; private set; }

    public Guid AssetId { get; private set; }

    public Guid BorrowerId { get; private set; }

    public Guid CreatedById { get; private set; }

    public DateOnly StartsOn { get; private set; }

    public DateOnly EndsOn { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public Guid? FulfilledByLoanId { get; private set; }

    public static Reservation Create(
        Guid id,
        Guid organizationId,
        Guid assetId,
        Guid borrowerId,
        Guid createdById,
        ReservationPeriod period,
        DateTimeOffset createdAt) =>
        new(id, organizationId, assetId, borrowerId, createdById, period, createdAt);

    public ReservationStatus StatusAt(DateOnly today)
    {
        if (CancelledAt is not null)
        {
            return ReservationStatus.Cancelled;
        }

        if (FulfilledByLoanId is not null)
        {
            return ReservationStatus.Fulfilled;
        }

        return EndsOn < today ? ReservationStatus.Expired : ReservationStatus.Active;
    }

    /// <summary>Vrai si la période de la réservation touche l'intervalle donné (bornes incluses).</summary>
    public bool OverlapsWith(DateOnly from, DateOnly to) => StartsOn <= to && from <= EndsOn;

    public void Cancel(DateTimeOffset now, DateOnly today)
    {
        EnsureActive(today);
        CancelledAt = now;
    }

    public void Fulfill(Guid loanId, DateOnly today)
    {
        EnsureActive(today);
        FulfilledByLoanId = loanId;
    }

    private void EnsureActive(DateOnly today)
    {
        if (StatusAt(today) != ReservationStatus.Active)
        {
            throw new BusinessRuleViolationException("RESERVATION_NOT_ACTIVE", "Cette réservation n'est plus active.");
        }
    }
}
