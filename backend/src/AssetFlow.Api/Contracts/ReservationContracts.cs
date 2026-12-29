namespace AssetFlow.Api.Contracts;

/// <summary>Réservation d'un actif pour un collaborateur. Les dates sont au format AAAA-MM-JJ, bornes incluses.</summary>
public sealed record CreateReservationRequest(Guid AssetId, Guid BorrowerId, DateOnly StartsOn, DateOnly EndsOn);

public sealed record UnreadCountResponse(int Count);
