using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Repositories;

internal sealed class AssetRepository(AppDbContext db) : IAssetRepository
{
    public Task<Asset?> GetAsync(Guid organizationId, Guid assetId, CancellationToken cancellationToken) =>
        db.Assets.FirstOrDefaultAsync(
            asset => asset.OrganizationId == organizationId && asset.Id == assetId,
            cancellationToken);

    /// <summary>
    /// SELECT ... FOR UPDATE : les prêts et l'archivage concurrents sur le même actif sont sérialisés.
    /// Doit être appelé dans une transaction, sinon le verrou est relâché immédiatement.
    /// </summary>
    public Task<Asset?> GetForUpdateAsync(Guid organizationId, Guid assetId, CancellationToken cancellationToken) =>
        db.Assets
            .FromSqlInterpolated($"SELECT * FROM assets WHERE organization_id = {organizationId} AND id = {assetId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    // SQL explicite : le code d'inventaire est une value object converti, EF ne sait pas le comparer en LINQ.
    public Task<bool> InventoryCodeExistsAsync(
        Guid organizationId,
        InventoryCode inventoryCode,
        Guid? excludedAssetId,
        CancellationToken cancellationToken)
    {
        var codeValue = inventoryCode.Value;
        var matches = db.Assets.FromSqlInterpolated(
            $"SELECT * FROM assets WHERE organization_id = {organizationId} AND inventory_code = {codeValue}");

        var query = excludedAssetId is { } excluded
            ? matches.Where(asset => asset.Id != excluded)
            : matches;

        return query.AnyAsync(cancellationToken);
    }

    public async Task AddAsync(Asset asset, CancellationToken cancellationToken)
    {
        await db.Assets.AddAsync(asset, cancellationToken);
    }
}
