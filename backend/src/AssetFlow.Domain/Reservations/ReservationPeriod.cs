using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Reservations;

/// <summary>
/// Période d'une réservation, bornes incluses. Elle ne commence pas dans le passé (RES-01) et ne dépasse pas un an.
/// </summary>
public sealed record ReservationPeriod
{
    public const int MaxDurationDays = 365;

    private ReservationPeriod(DateOnly startsOn, DateOnly endsOn)
    {
        StartsOn = startsOn;
        EndsOn = endsOn;
    }

    public DateOnly StartsOn { get; }

    public DateOnly EndsOn { get; }

    public static ReservationPeriod Create(DateOnly startsOn, DateOnly endsOn, DateOnly today)
    {
        if (startsOn < today)
        {
            throw new InvalidValueException("startsOn", "La réservation ne peut pas commencer dans le passé.");
        }

        if (endsOn < startsOn)
        {
            throw new InvalidValueException("endsOn", "La fin de la réservation doit être postérieure ou égale au début.");
        }

        if (endsOn.DayNumber - startsOn.DayNumber > MaxDurationDays)
        {
            throw new InvalidValueException("endsOn", $"Une réservation ne peut pas dépasser {MaxDurationDays} jours.");
        }

        return new ReservationPeriod(startsOn, endsOn);
    }
}
