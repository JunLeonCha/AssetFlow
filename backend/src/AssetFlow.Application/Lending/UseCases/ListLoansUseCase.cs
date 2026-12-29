using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Lending.Dtos;
using AssetFlow.Application.Lending.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Lending.UseCases;

public sealed class ListLoansUseCase(ILoanQueries queries, IClock clock)
{
    public async Task<PagedResult<LoanDto>> ExecuteAsync(
        CurrentUser currentUser,
        LoanFilter filter,
        PageQuery page,
        CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        return await queries.ListAsync(currentUser.OrganizationId, filter, page, clock.UtcNow, cancellationToken);
    }
}
