using AssetFlow.Application.Lending.Ports;
using AssetFlow.Domain.Lending;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Repositories;

internal sealed class LoanRepository(AppDbContext db) : ILoanRepository
{
    /// <summary>SELECT ... FOR UPDATE : deux retours simultanés ne peuvent pas clôturer le même emprunt deux fois.</summary>
    public Task<Loan?> GetForUpdateAsync(Guid organizationId, Guid loanId, CancellationToken cancellationToken) =>
        db.Loans
            .FromSqlInterpolated($"SELECT * FROM loans WHERE organization_id = {organizationId} AND id = {loanId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Loan?> FindOpenForAssetAsync(Guid organizationId, Guid assetId, CancellationToken cancellationToken) =>
        db.Loans.FirstOrDefaultAsync(
            loan => loan.OrganizationId == organizationId
                && loan.AssetId == assetId
                && loan.ReturnedAt == null,
            cancellationToken);

    public async Task AddAsync(Loan loan, CancellationToken cancellationToken)
    {
        await db.Loans.AddAsync(loan, cancellationToken);
    }
}
