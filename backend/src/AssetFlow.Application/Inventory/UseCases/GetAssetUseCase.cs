using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Inventory.Dtos;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Inventory.UseCases;

public sealed class GetAssetUseCase(IAssetQueries queries, IClock clock)
{
    public async Task<AssetDto> ExecuteAsync(CurrentUser currentUser, Guid assetId, CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        return await queries.GetAsync(currentUser.OrganizationId, assetId, clock.UtcNow, cancellationToken)
            ?? throw new NotFoundException("Actif introuvable.");
    }
}
