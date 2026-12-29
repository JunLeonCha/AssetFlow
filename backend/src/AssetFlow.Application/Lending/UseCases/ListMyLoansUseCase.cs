using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Lending.Dtos;
using AssetFlow.Application.Lending.Ports;

namespace AssetFlow.Application.Lending.UseCases;

/// <summary>Emprunts de l'appelant. Tout membre y a accès, et seulement pour ses propres emprunts.</summary>
public sealed class ListMyLoansUseCase(ILoanQueries queries, IClock clock)
{
    public async Task<PagedResult<LoanDto>> ExecuteAsync(
        CurrentUser currentUser,
        LoanStatusFilter status,
        PageQuery page,
        CancellationToken cancellationToken)
    {
        var filter = new LoanFilter(status, AssetId: null, BorrowerId: currentUser.UserId);

        return await queries.ListAsync(currentUser.OrganizationId, filter, page, clock.UtcNow, cancellationToken);
    }
}
