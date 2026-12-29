using AssetFlow.Domain.Inventory;

namespace AssetFlow.Application.Inventory.Dtos;

public sealed record AssetDto(
    Guid Id,
    string InventoryCode,
    string Name,
    string? Category,
    string? SerialNumber,
    AssetStatus Status,
    DateTimeOffset? ArchivedAt,
    DateTimeOffset CreatedAt,
    AssetLoanInfo? CurrentLoan);

/// <summary>Emprunt en cours d'un actif, avec le détenteur et le fait que l'échéance est dépassée.</summary>
public sealed record AssetLoanInfo(
    Guid LoanId,
    Guid BorrowerId,
    string BorrowerName,
    DateTimeOffset CheckedOutAt,
    DateTimeOffset? DueAt,
    bool IsOverdue);
