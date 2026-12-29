namespace AssetFlow.Application.Lending.Dtos;

/// <summary>Filtre d'état des emprunts. <c>Active</c> inclut les emprunts en retard.</summary>
public enum LoanStatusFilter
{
    All = 0,
    Active = 1,
    Overdue = 2,
    Returned = 3,
}

public sealed record LoanFilter(LoanStatusFilter Status, Guid? AssetId, Guid? BorrowerId);
