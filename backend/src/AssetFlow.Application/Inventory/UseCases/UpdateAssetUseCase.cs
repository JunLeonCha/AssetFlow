using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Inventory.Dtos;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;

namespace AssetFlow.Application.Inventory.UseCases;

public sealed class UpdateAssetUseCase(
    IAssetRepository assets,
    IAssetQueries queries,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>
    /// Mise à jour partielle : une valeur absente (null) laisse le champ inchangé.
    /// Une chaîne vide efface la catégorie ou le numéro de série.
    /// </summary>
    public sealed record Command(string? InventoryCode, string? Name, string? Category, string? SerialNumber);

    public async Task<AssetDto> ExecuteAsync(
        CurrentUser currentUser,
        Guid assetId,
        Command command,
        CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        await unitOfWork.ExecuteAsync(async ct =>
        {
            var asset = await assets.GetAsync(currentUser.OrganizationId, assetId, ct)
                ?? throw new NotFoundException("Actif introuvable.");

            var code = command.InventoryCode is null ? asset.InventoryCode : InventoryCode.Create(command.InventoryCode);
            if (code != asset.InventoryCode
                && await assets.InventoryCodeExistsAsync(currentUser.OrganizationId, code, asset.Id, ct))
            {
                throw new ConflictException("INVENTORY_CODE_TAKEN", "Ce code d'inventaire existe déjà dans l'espace.");
            }

            var name = command.Name is null ? asset.Name : AssetName.Create(command.Name);
            var category = command.Category is null ? asset.Category : AssetCategory.Create(command.Category);
            var serialNumber = command.SerialNumber is null
                ? asset.SerialNumber
                : SerialNumber.Create(command.SerialNumber);

            asset.ChangeDetails(code, name, category, serialNumber);
        }, cancellationToken);

        return await queries.GetAsync(currentUser.OrganizationId, assetId, clock.UtcNow, cancellationToken)
            ?? throw new NotFoundException("Actif introuvable.");
    }
}
