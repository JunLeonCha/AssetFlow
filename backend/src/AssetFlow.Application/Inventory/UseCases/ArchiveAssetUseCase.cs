using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Inventory.Dtos;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Application.Lending.Ports;
using AssetFlow.Application.Reservations.Ports;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Reservations;

namespace AssetFlow.Application.Inventory.UseCases;

public sealed class ArchiveAssetUseCase(
    IAssetRepository assets,
    ILoanRepository loans,
    IReservationRepository reservations,
    IAssetQueries queries,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<AssetDto> ExecuteAsync(CurrentUser currentUser, Guid assetId, CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        await unitOfWork.ExecuteAsync(async ct =>
        {
            // Le verrou sur l'actif fait attendre un prêt concurrent jusqu'à la fin de l'archivage, et inversement (AS-03).
            var asset = await assets.GetForUpdateAsync(currentUser.OrganizationId, assetId, ct)
                ?? throw new NotFoundException("Actif introuvable.");
            var now = clock.UtcNow;
            var today = DateOnly.FromDateTime(now.UtcDateTime);

            var openLoan = await loans.FindOpenForAssetAsync(currentUser.OrganizationId, asset.Id, ct);
            var activeReservations = await reservations.ListActiveForAssetAsync(currentUser.OrganizationId, asset.Id, today, ct);
            ReservationPolicy.EnsureAssetCanBeArchived(activeReservations, today);

            asset.Archive(openLoan is not null, now);
        }, cancellationToken);

        return await queries.GetAsync(currentUser.OrganizationId, assetId, clock.UtcNow, cancellationToken)
            ?? throw new NotFoundException("Actif introuvable.");
    }
}
