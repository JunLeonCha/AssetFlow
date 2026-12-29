using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Identity.Dtos;

namespace AssetFlow.Application.Identity.Ports;

public interface IMemberQueries
{
    Task<PagedResult<MemberDto>> ListAsync(Guid organizationId, PageQuery page, CancellationToken cancellationToken);

    Task<MemberDto?> FindAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken);
}
