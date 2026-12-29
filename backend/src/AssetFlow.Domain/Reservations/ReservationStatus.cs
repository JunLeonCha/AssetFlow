namespace AssetFlow.Domain.Reservations;

/// <summary>État d'une réservation. Calculé à la lecture à partir de l'annulation, du prêt qui l'honore et de la date.</summary>
public enum ReservationStatus
{
    Active = 0,
    Expired = 1,
    Fulfilled = 2,
    Cancelled = 3,
}
