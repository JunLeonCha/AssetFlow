namespace AssetFlow.Domain.Lending;

/// <summary>État d'un emprunt. Le retard est calculé à la lecture (AS-06), jamais stocké.</summary>
public enum LoanStatus
{
    Active = 0,
    Overdue = 1,
    Returned = 2,
}
