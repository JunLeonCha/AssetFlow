using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Identity.Dtos;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Tests.Support;

public sealed class FakeUserRepository(FakeStore store) : IUserRepository
{
    public Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<User?>(store.Users.GetValueOrDefault(userId));

    public Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(store.Users.Values.FirstOrDefault(user => user.Email.Value == normalizedEmail));

    public Task AddAsync(User user, CancellationToken cancellationToken)
    {
        store.Users[user.Id] = user;
        return Task.CompletedTask;
    }
}

public sealed class FakeOrganizationRepository(FakeStore store) : IOrganizationRepository
{
    public Task<Organization?> FindByIdAsync(Guid organizationId, CancellationToken cancellationToken) =>
        Task.FromResult<Organization?>(store.Organizations.GetValueOrDefault(organizationId));

    public Task<Organization?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(store.OrganizationOfUser(userId));

    public Task<Organization?> GetForUpdateAsync(Guid organizationId, CancellationToken cancellationToken) =>
        FindByIdAsync(organizationId, cancellationToken);

    public Task AddAsync(Organization organization, CancellationToken cancellationToken)
    {
        store.Organizations[organization.Id] = organization;
        return Task.CompletedTask;
    }
}

public sealed class FakeSessionRepository(FakeStore store) : ISessionRepository
{
    public Task<Session?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(store.Sessions.FirstOrDefault(session => session.TokenHash == tokenHash));

    public Task AddAsync(Session session, CancellationToken cancellationToken)
    {
        store.Sessions.Add(session);
        return Task.CompletedTask;
    }

    public Task DeleteByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        store.Sessions.RemoveAll(session => session.TokenHash == tokenHash);
        return Task.CompletedTask;
    }

    public Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        store.Sessions.RemoveAll(session => session.ExpiresAt <= now);
        return Task.CompletedTask;
    }
}

public sealed class FakeMemberQueries(FakeStore store) : IMemberQueries
{
    public Task<PagedResult<MemberDto>> ListAsync(Guid organizationId, PageQuery page, CancellationToken cancellationToken)
    {
        var all = Members(organizationId).ToList();
        var items = all.Skip(page.Skip).Take(page.PageSize).ToList();

        return Task.FromResult(new PagedResult<MemberDto>(items, page.Page, page.PageSize, all.Count));
    }

    public Task<MemberDto?> FindAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Members(organizationId).FirstOrDefault(member => member.UserId == userId));

    public Task<bool> ExistsAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(
            store.Organizations.GetValueOrDefault(organizationId)?.FindMembership(userId) is not null);

    private IEnumerable<MemberDto> Members(Guid organizationId)
    {
        var organization = store.Organizations.GetValueOrDefault(organizationId);
        if (organization is null)
        {
            return [];
        }

        return organization.Memberships.Select(membership =>
        {
            var user = store.Users[membership.UserId];
            return new MemberDto(
                membership.UserId,
                user.Email.Value,
                user.DisplayName.Value,
                membership.Role,
                membership.JoinedAt);
        });
    }
}
