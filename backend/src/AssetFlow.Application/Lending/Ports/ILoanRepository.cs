using AssetFlow.Domain.Lending;

namespace AssetFlow.Application.Lending.Ports;

public interface ILoanRepository
{
    /// <summary>Verrouille l'emprunt (SELECT ... FOR UPDATE). Doit être appelé dans une transaction.</summary>
    Task<Loan?> GetForUpdateAsync(Guid organizationId, Guid loanId, CancellationToken cancellationToken);

    /// <summary>Emprunt ouvert de l'actif, s'il existe (AS-02).</summary>
    Task<Loan?> FindOpenForAssetAsync(Guid organizationId, Guid assetId, CancellationToken cancellationToken);

    Task AddAsync(Loan loan, CancellationToken cancellationToken);
}
