using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Identity.Dtos;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Queries;

/// <summary>
/// Lecture des collaborateurs. Filtrage et tri portent sur l'entité <see cref="Membership"/> ; les noms viennent
/// ensuite d'une requête sur les utilisateurs. Évite les projections suivies de Where/OrderBy, que EF Core ne traduit pas.
/// </summary>
internal sealed class MemberQueries(AppDbContext db) : IMemberQueries
{
    public async Task<PagedResult<MemberDto>> ListAsync(Guid organizationId, PageQuery page, CancellationToken cancellationToken)
    {
        var memberships = db.Memberships.AsNoTracking().Where(membership => membership.OrganizationId == organizationId);
        var total = await memberships.CountAsync(cancellationToken);
        var rows = await memberships
            .OrderBy(membership => membership.JoinedAt)
            .ThenBy(membership => membership.UserId)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        var users = await LoadUsersAsync(rows.Select(membership => membership.UserId), cancellationToken);
        var items = rows.Select(membership => ToDto(membership, users)).ToList();

        return new PagedResult<MemberDto>(items, page.Page, page.PageSize, total);
    }

    public async Task<MemberDto?> FindAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken)
    {
        var membership = await db.Memberships.AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.OrganizationId == organizationId && candidate.UserId == userId,
                cancellationToken);
        if (membership is null)
        {
            return null;
        }

        var users = await LoadUsersAsync([userId], cancellationToken);
        return ToDto(membership, users);
    }

    public Task<bool> ExistsAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken) =>
        db.Memberships.AnyAsync(
            membership => membership.OrganizationId == organizationId && membership.UserId == userId,
            cancellationToken);

    private async Task<Dictionary<Guid, User>> LoadUsersAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToArray();

        return await db.Users.AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, cancellationToken);
    }

    private static MemberDto ToDto(Membership membership, IReadOnlyDictionary<Guid, User> users)
    {
        var user = users[membership.UserId];

        return new MemberDto(
            membership.UserId,
            user.Email.Value,
            user.DisplayName.Value,
            membership.Role,
            membership.JoinedAt);
    }
}
