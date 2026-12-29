using AssetFlow.Domain.Common;
using AssetFlow.Domain.Inventory;

namespace AssetFlow.Domain.Lending;

/// <summary>
/// Règles de prêt qui relient un actif à ses emprunts. L'appelant doit avoir verrouillé l'actif
/// (SELECT ... FOR UPDATE) avant de lire <paramref name="openLoan"/>, sinon la règle AS-02 n'est pas garantie.
/// </summary>
public static class LendingPolicy
{
    /// <summary>AS-02 : un seul prêt actif par actif. AS-03 : un actif archivé n'est pas prêtable.</summary>
    public static void EnsureCanLend(Asset asset, Loan? openLoan)
    {
        if (asset.IsArchived)
        {
            throw new BusinessRuleViolationException("ASSET_ARCHIVED", "Un actif archivé ne peut pas être prêté.");
        }

        if (openLoan is not null)
        {
            throw new BusinessRuleViolationException("ASSET_ALREADY_LOANED", "Cet actif est déjà prêté.");
        }
    }
}
