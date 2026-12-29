using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Identity.UseCases;
using AssetFlow.Application.Tests.Support;
using AssetFlow.Domain.Common;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Tests.Identity;

public class MemberUseCaseTests
{
    [Fact]
    public async Task An_admin_creates_a_collaborator_in_their_own_workspace()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");

        var member = await world.CreateMember.ExecuteAsync(
            tenant.Admin,
            new CreateMemberUseCase.Command("Alice@Atelier.test", "Alice Martin", "mot-de-passe-initial", Role.Member),
            default);

        Assert.Equal("alice@atelier.test", member.Email);
        Assert.Equal(Role.Member, member.Role);
        Assert.Equal(Role.Member, world.Store.Organizations[tenant.OrganizationId].FindMembership(member.UserId)!.Role);
    }

    [Theory]
    [InlineData(nameof(Role.Manager))]
    [InlineData(nameof(Role.Member))]
    public async Task Only_an_admin_creates_accounts(string roleName)
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var caller = roleName == nameof(Role.Manager) ? tenant.Manager : tenant.Member;

        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            world.CreateMember.ExecuteAsync(
                caller,
                new CreateMemberUseCase.Command("bob@atelier.test", "Bob", "mot-de-passe-initial", Role.Member),
                default));

        Assert.NotNull(exception);
    }

    [Fact]
    public async Task Creating_an_account_with_an_existing_email_is_a_conflict()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var command = new CreateMemberUseCase.Command("bob@atelier.test", "Bob", "mot-de-passe-initial", Role.Member);
        await world.CreateMember.ExecuteAsync(tenant.Admin, command, default);

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            world.CreateMember.ExecuteAsync(tenant.Admin, command, default));

        Assert.Equal("EMAIL_ALREADY_USED", exception.Code);
    }

    [Fact]
    public async Task Managers_can_list_members_but_collaborators_cannot()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");

        var page = await world.ListMembers.ExecuteAsync(tenant.Manager, PageOf(1, 20), default);
        Assert.Equal(3, page.Total);

        await Assert.ThrowsAsync<ForbiddenException>(() => world.ListMembers.ExecuteAsync(tenant.Member, PageOf(1, 20), default));
    }

    [Fact]
    public async Task The_last_admin_cannot_be_demoted()  // invariant du domaine, exposé par le cas d'usage
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");

        var exception = await Assert.ThrowsAsync<AssetFlow.Domain.Common.BusinessRuleViolationException>(() =>
            world.ChangeMemberRole.ExecuteAsync(tenant.Admin, tenant.Admin.UserId, Role.Manager, default));

        Assert.Equal("LAST_ADMIN_REQUIRED", exception.Code);
    }

    [Fact]
    public async Task An_admin_can_promote_a_collaborator_to_manager()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");

        var updated = await world.ChangeMemberRole.ExecuteAsync(tenant.Admin, tenant.Member.UserId, Role.Manager, default);

        Assert.Equal(Role.Manager, updated.Role);
    }

    [Fact]
    public async Task Changing_the_role_of_a_user_from_another_workspace_is_not_found()  // CA-04 : pas de fuite inter-espaces
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var other = world.AddTenant("Autre atelier");

        await Assert.ThrowsAsync<NotFoundException>(() =>
            world.ChangeMemberRole.ExecuteAsync(tenant.Admin, other.Member.UserId, Role.Manager, default));
    }

    private static AssetFlow.Application.Common.Paging.PageQuery PageOf(int page, int size) =>
        AssetFlow.Application.Common.Paging.PageQuery.Create(page, size);
}
