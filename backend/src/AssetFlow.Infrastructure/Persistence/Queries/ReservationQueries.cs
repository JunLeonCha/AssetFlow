using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Reservations.Dtos;
using AssetFlow.Application.Reservations.Ports;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Reservations;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Queries;

/// <summary>
/// Lecture des réservations. Filtrage et tri portent sur l'entité ; les noms de l'actif et de l'emprunteur
/// sont chargés ensuite (même approche que les emprunts, pour rester traduisible par EF Core).
/// </summary>
internal sealed class ReservationQueries(AppDbContext db) : IReservationQueries
{
    public async Task<ReservationDto?> GetAsync(Guid organizationId, Guid reservationId, DateOnly today, CancellationToken cancellationToken)
    {
        var reservation = await db.Reservations.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.OrganizationId == organizationId && candidate.Id == reservationId, cancellationToken);
        if (reservation is null)
        {
            return null;
        }

        var names = await LoadNamesAsync([reservation], cancellationToken);
        return ToDto(reservation, names, today);
    }

    public async Task<PagedResult<ReservationDto>> ListAsync(
        Guid organizationId,
        ReservationFilter filter,
        PageQuery page,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var reservations = Filter(organizationId, filter, today);
        var total = await reservations.CountAsync(cancellationToken);
        var rows = await reservations
            .OrderByDescending(reservation => reservation.StartsOn)
            .ThenBy(reservation => reservation.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        var names = await LoadNamesAsync(rows, cancellationToken);
        var items = rows.Select(reservation => ToDto(reservation, names, today)).ToList();

        return new PagedResult<ReservationDto>(items, page.Page, page.PageSize, total);
    }

    /// <summary>Les filtres reprennent exactement les règles de <see cref="Reservation.StatusAt"/>.</summary>
    private IQueryable<Reservation> Filter(Guid organizationId, ReservationFilter filter, DateOnly today)
    {
        var reservations = db.Reservations.AsNoTracking().Where(reservation => reservation.OrganizationId == organizationId);

        if (filter.AssetId is { } assetId)
        {
            reservations = reservations.Where(reservation => reservation.AssetId == assetId);
        }

        if (filter.BorrowerId is { } borrowerId)
        {
            reservations = reservations.Where(reservation => reservation.BorrowerId == borrowerId);
        }

        return filter.Status switch
        {
            ReservationStatusFilter.Active => reservations.Where(reservation =>
                reservation.CancelledAt == null && reservation.FulfilledByLoanId == null && reservation.EndsOn >= today),
            ReservationStatusFilter.Expired => reservations.Where(reservation =>
                reservation.CancelledAt == null && reservation.FulfilledByLoanId == null && reservation.EndsOn < today),
            ReservationStatusFilter.Fulfilled => reservations.Where(reservation =>
                reservation.CancelledAt == null && reservation.FulfilledByLoanId != null),
            ReservationStatusFilter.Cancelled => reservations.Where(reservation => reservation.CancelledAt != null),
            _ => reservations,
        };
    }

    private async Task<ReservationNames> LoadNamesAsync(IReadOnlyCollection<Reservation> reservations, CancellationToken cancellationToken)
    {
        var assetIds = reservations.Select(reservation => reservation.AssetId).Distinct().ToArray();
        var borrowerIds = reservations.Select(reservation => reservation.BorrowerId).Distinct().ToArray();

        var assets = await db.Assets.AsNoTracking()
            .Where(asset => assetIds.Contains(asset.Id))
            .ToDictionaryAsync(asset => asset.Id, cancellationToken);
        var borrowers = await db.Users.AsNoTracking()
            .Where(user => borrowerIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, cancellationToken);

        return new ReservationNames(assets, borrowers);
    }

    private static ReservationDto ToDto(Reservation reservation, ReservationNames names, DateOnly today)
    {
        var asset = names.Assets[reservation.AssetId];
        var borrower = names.Borrowers[reservation.BorrowerId];

        return new ReservationDto(
            reservation.Id,
            reservation.AssetId,
            asset.InventoryCode.Value,
            asset.Name.Value,
            reservation.BorrowerId,
            borrower.DisplayName.Value,
            reservation.StartsOn,
            reservation.EndsOn,
            reservation.CreatedAt,
            reservation.CancelledAt,
            reservation.FulfilledByLoanId,
            reservation.StatusAt(today));
    }

    private sealed record ReservationNames(Dictionary<Guid, Asset> Assets, Dictionary<Guid, User> Borrowers);
}
