using AssetFlow.Domain.Lending;

namespace AssetFlow.Application.Lending.Dtos;

public sealed record LoanDto(
    Guid Id,
    Guid AssetId,
    string AssetInventoryCode,
    string AssetName,
    Guid BorrowerId,
    string BorrowerName,
    DateTimeOffset CheckedOutAt,
    DateTimeOffset? DueAt,
    DateTimeOffset? ReturnedAt,
    LoanStatus Status);
