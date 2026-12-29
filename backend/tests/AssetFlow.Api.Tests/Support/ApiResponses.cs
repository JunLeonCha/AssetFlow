namespace AssetFlow.Api.Tests.Support;

// Miroirs des réponses JSON de l'API. Les rôles et statuts sont lus comme des chaînes MAJUSCULES,
// exactement comme le contrat public.

public sealed record ProfileResponse(
    Guid Id,
    string Email,
    string DisplayName,
    string Role,
    Guid OrganizationId,
    string OrganizationName);

public sealed record MemberResponse(Guid UserId, string Email, string DisplayName, string Role, DateTimeOffset JoinedAt);

public sealed record AssetResponse(
    Guid Id,
    string InventoryCode,
    string Name,
    string? Category,
    string? SerialNumber,
    string Status,
    DateTimeOffset? ArchivedAt,
    DateTimeOffset CreatedAt,
    CurrentLoanResponse? CurrentLoan);

public sealed record CurrentLoanResponse(
    Guid LoanId,
    Guid BorrowerId,
    string BorrowerName,
    DateTimeOffset CheckedOutAt,
    DateTimeOffset? DueAt,
    bool IsOverdue);

public sealed record LoanResponse(
    Guid Id,
    Guid AssetId,
    string AssetInventoryCode,
    string AssetName,
    Guid BorrowerId,
    string BorrowerName,
    DateTimeOffset CheckedOutAt,
    DateTimeOffset? DueAt,
    DateTimeOffset? ReturnedAt,
    string Status);

public sealed record PageResponse<T>(List<T> Items, int Page, int PageSize, int Total);

public sealed record ErrorResponse(ErrorBody Error);

public sealed record ErrorBody(string Code, string Message, string RequestId, Dictionary<string, string[]>? Fields);
