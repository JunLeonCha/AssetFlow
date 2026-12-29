namespace AssetFlow.Api.Tests.Support;

// Miroirs des réponses V2 (réservations, notifications).

public sealed record ReservationResponse(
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
    string Status);

public sealed record NotificationResponse(Guid Id, string Kind, string Message, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);

public sealed record UnreadCountResponse(int Count);
