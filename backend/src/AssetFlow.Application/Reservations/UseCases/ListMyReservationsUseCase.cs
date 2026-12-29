using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Reservations.Dtos;
using AssetFlow.Application.Reservations.Ports;

namespace AssetFlow.Application.Reservations.UseCases;

/// <summary>Réservations de l'utilisateur connecté. Tout membre y a accès, et seulement pour lui-même.</summary>
public sealed class ListMyReservationsUseCase(IReservationQueries queries, IClock clock)
{
    public async Task<PagedResult<ReservationDto>> ExecuteAsync(
        CurrentUser currentUser,
        ReservationStatusFilter status,
        PageQuery page,
        CancellationToken cancellationToken)
    {
        var filter = new ReservationFilter(status, AssetId: null, BorrowerId: currentUser.UserId);

        return await queries.ListAsync(
            currentUser.OrganizationId,
            filter,
            page,
            DateOnly.FromDateTime(clock.UtcNow.UtcDateTime),
            cancellationToken);
    }
}
