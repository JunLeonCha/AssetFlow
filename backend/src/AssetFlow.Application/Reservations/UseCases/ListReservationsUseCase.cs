using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Reservations.Dtos;
using AssetFlow.Application.Reservations.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Reservations.UseCases;

/// <summary>Réservations de l'espace, pour les gestionnaires.</summary>
public sealed class ListReservationsUseCase(IReservationQueries queries, IClock clock)
{
    public async Task<PagedResult<ReservationDto>> ExecuteAsync(
        CurrentUser currentUser,
        ReservationFilter filter,
        PageQuery page,
        CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        return await queries.ListAsync(
            currentUser.OrganizationId,
            filter,
            page,
            DateOnly.FromDateTime(clock.UtcNow.UtcDateTime),
            cancellationToken);
    }
}
