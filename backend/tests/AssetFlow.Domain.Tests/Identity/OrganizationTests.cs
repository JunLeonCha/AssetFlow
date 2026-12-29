using AssetFlow.Domain.Common;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Domain.Tests.Identity;

public class OrganizationTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AddMember_rejects_a_user_who_is_already_a_member()
    {
        var organization = NewOrganization();
        var userId = Guid.NewGuid();
        organization.AddMember(userId, Role.Member, Now);

        var exception = Assert.Throws<BusinessRuleViolationException>(() => organization.AddMember(userId, Role.Manager, Now));

        Assert.Equal("ALREADY_MEMBER", exception.Code);
    }

    [Fact]
    public void Demoting_the_last_admin_is_refused()
    {
        var organization = NewOrganization();
        var admin = Guid.NewGuid();
        organization.AddMember(admin, Role.Admin, Now);

        var exception = Assert.Throws<BusinessRuleViolationException>(
            () => organization.ChangeMemberRole(admin, Role.Manager));

        Assert.Equal("LAST_ADMIN_REQUIRED", exception.Code);
        Assert.Equal(Role.Admin, organization.FindMembership(admin)!.Role);
    }

    [Fact]
    public void An_admin_can_be_demoted_when_another_admin_remains()
    {
        var organization = NewOrganization();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        organization.AddMember(first, Role.Admin, Now);
        organization.AddMember(second, Role.Admin, Now);

        organization.ChangeMemberRole(first, Role.Member);

        Assert.Equal(Role.Member, organization.FindMembership(first)!.Role);
        Assert.Equal(Role.Admin, organization.FindMembership(second)!.Role);
    }

    [Fact]
    public void A_member_can_be_promoted_to_manager()
    {
        var organization = NewOrganization();
        var member = Guid.NewGuid();
        organization.AddMember(member, Role.Member, Now);

        organization.ChangeMemberRole(member, Role.Manager);

        Assert.Equal(Role.Manager, organization.FindMembership(member)!.Role);
    }

    private static Organization NewOrganization() =>
        new(Guid.NewGuid(), WorkspaceName.Create("Atelier Lumière"), Now);
}
