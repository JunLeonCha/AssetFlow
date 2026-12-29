using AssetFlow.Domain.Reservations;

namespace AssetFlow.Application.Reservations.Dtos;

public sealed record ReservationDto(
    Guid Id,
    Guid AssetId,
    string AssetInventoryCode,
    string AssetName,
    Guid BorrowerId,
    string BorrowerName,
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CancelledAt,
    Guid? FulfilledByLoanId,
    ReservationStatus Status);

/// <summary>Filtre d'état des réservations. <c>Active</c> inclut celles qui sont en cours aujourd'hui.</summary>
public enum ReservationStatusFilter
{
    All = 0,
    Active = 1,
    Expired = 2,
    Fulfilled = 3,
    Cancelled = 4,
}

public sealed record ReservationFilter(ReservationStatusFilter Status, Guid? AssetId, Guid? BorrowerId);
