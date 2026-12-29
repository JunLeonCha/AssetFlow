namespace AssetFlow.Application.Notifications.Ports;

/// <summary>Prêt ouvert et échu, avec les managers de son espace qui doivent être prévenus.</summary>
public sealed record OverdueLoanFact(
    Guid OrganizationId,
    Guid LoanId,
    Guid BorrowerId,
    string BorrowerName,
    string AssetCode,
    string AssetName,
    DateOnly DueOn,
    IReadOnlyList<Guid> ManagerIds);

/// <summary>Réservation non annulée ni honorée dont la période commence à la date demandée.</summary>
public sealed record StartingReservationFact(
    Guid OrganizationId,
    Guid ReservationId,
    Guid BorrowerId,
    string AssetCode,
    string AssetName,
    DateOnly EndsOn);

/// <summary>
/// Source des rappels périodiques. Elle n'est pas filtrée par espace : c'est un traitement système, qui produit
/// des notifications rattachées chacune à l'espace de son fait générateur.
/// </summary>
public interface IDueNotificationSource
{
    Task<IReadOnlyList<OverdueLoanFact>> ListOverdueLoansAsync(DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyList<StartingReservationFact>> ListReservationsStartingOnAsync(
        DateOnly day,
        CancellationToken cancellationToken);
}
