using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Reservations.Dtos;

namespace AssetFlow.Application.Reservations.Ports;

public interface IReservationQueries
{
    Task<ReservationDto?> GetAsync(Guid organizationId, Guid reservationId, DateOnly today, CancellationToken cancellationToken);

    Task<PagedResult<ReservationDto>> ListAsync(
        Guid organizationId,
        ReservationFilter filter,
        PageQuery page,
        DateOnly today,
        CancellationToken cancellationToken);
}
