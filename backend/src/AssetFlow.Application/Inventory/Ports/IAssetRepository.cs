using AssetFlow.Domain.Inventory;

namespace AssetFlow.Application.Inventory.Ports;

public interface IAssetRepository
{
    Task<Asset?> GetAsync(Guid organizationId, Guid assetId, CancellationToken cancellationToken);

    /// <summary>Verrouille l'actif (SELECT ... FOR UPDATE). Doit être appelé dans une transaction.</summary>
    Task<Asset?> GetForUpdateAsync(Guid organizationId, Guid assetId, CancellationToken cancellationToken);

    Task<bool> InventoryCodeExistsAsync(
        Guid organizationId,
        InventoryCode inventoryCode,
        Guid? excludedAssetId,
        CancellationToken cancellationToken);

    Task AddAsync(Asset asset, CancellationToken cancellationToken);
}
