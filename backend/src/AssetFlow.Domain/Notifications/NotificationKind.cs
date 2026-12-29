namespace AssetFlow.Domain.Notifications;

/// <summary>Nature d'une notification. Le message lisible est construit par la couche application.</summary>
public enum NotificationKind
{
    LoanStarted = 0,
    LoanOverdue = 1,
    ReservationCreated = 2,
    ReservationCancelled = 3,
    ReservationStarting = 4,
}
