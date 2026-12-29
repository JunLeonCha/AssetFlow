using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Inventory.Dtos;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;

namespace AssetFlow.Application.Inventory.UseCases;

public sealed class CreateAssetUseCase(
    IAssetRepository assets,
    IAssetQueries queries,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public sealed record Command(string InventoryCode, string Name, string? Category, string? SerialNumber);

    public async Task<AssetDto> ExecuteAsync(CurrentUser currentUser, Command command, CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        var code = InventoryCode.Create(command.InventoryCode);
        var name = AssetName.Create(command.Name);
        var category = AssetCategory.Create(command.Category);
        var serialNumber = SerialNumber.Create(command.SerialNumber);

        if (await assets.InventoryCodeExistsAsync(currentUser.OrganizationId, code, null, cancellationToken))
        {
            throw new ConflictException("INVENTORY_CODE_TAKEN", "Ce code d'inventaire existe déjà dans l'espace.");
        }

        var now = clock.UtcNow;
        var asset = Asset.Register(Guid.CreateVersion7(), currentUser.OrganizationId, code, name, category, serialNumber, now);

        await unitOfWork.ExecuteAsync(async ct => await assets.AddAsync(asset, ct), cancellationToken);

        return await queries.GetAsync(currentUser.OrganizationId, asset.Id, now, cancellationToken)
            ?? throw new NotFoundException("Actif introuvable.");
    }
}
