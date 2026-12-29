using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Inventory.Dtos;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Inventory.UseCases;

public sealed class ListAssetsUseCase(IAssetQueries queries, IClock clock)
{
    public async Task<PagedResult<AssetDto>> ExecuteAsync(
        CurrentUser currentUser,
        AssetListFilter filter,
        PageQuery page,
        CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        return await queries.ListAsync(currentUser.OrganizationId, filter, page, clock.UtcNow, cancellationToken);
    }
}
