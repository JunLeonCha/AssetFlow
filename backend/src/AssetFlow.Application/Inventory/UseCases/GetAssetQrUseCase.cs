using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Common.Settings;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Inventory.UseCases;

/// <summary>Génère l'étiquette QR d'un actif. Elle pointe vers la fiche de l'actif dans l'application.</summary>
public sealed class GetAssetQrUseCase(
    IAssetQueries queries,
    IQrCodeRenderer qrCodes,
    AppSettings settings,
    IClock clock)
{
    public async Task<string> ExecuteAsync(CurrentUser currentUser, Guid assetId, CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        _ = await queries.GetAsync(currentUser.OrganizationId, assetId, clock.UtcNow, cancellationToken)
            ?? throw new NotFoundException("Actif introuvable.");

        return qrCodes.RenderSvg($"{settings.PublicOrigin.TrimEnd('/')}/inventaire/{assetId}");
    }
}
