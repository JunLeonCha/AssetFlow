using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Lending.Dtos;

namespace AssetFlow.Application.Lending.Ports;

public interface ILoanQueries
{
    Task<LoanDto?> GetAsync(Guid organizationId, Guid loanId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<PagedResult<LoanDto>> ListAsync(
        Guid organizationId,
        LoanFilter filter,
        PageQuery page,
        DateTimeOffset now,
        CancellationToken cancellationToken);
}
