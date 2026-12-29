using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Inventory.Dtos;

namespace AssetFlow.Application.Inventory.Ports;

public interface IAssetQueries
{
    Task<AssetDto?> GetAsync(Guid organizationId, Guid assetId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<PagedResult<AssetDto>> ListAsync(
        Guid organizationId,
        AssetListFilter filter,
        PageQuery page,
        DateTimeOffset now,
        CancellationToken cancellationToken);
}
