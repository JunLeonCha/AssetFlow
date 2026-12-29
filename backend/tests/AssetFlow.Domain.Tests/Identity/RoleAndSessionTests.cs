using AssetFlow.Domain.Identity;

namespace AssetFlow.Domain.Tests.Identity;

public class RoleAndSessionTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(Role.Member, Role.Manager, false)]
    [InlineData(Role.Manager, Role.Manager, true)]
    [InlineData(Role.Admin, Role.Manager, true)]
    [InlineData(Role.Member, Role.Member, true)]
    [InlineData(Role.Manager, Role.Admin, false)]
    public void Roles_include_the_rights_of_the_roles_below_them(Role role, Role required, bool expected)
    {
        Assert.Equal(expected, role.IsAtLeast(required));
    }

    [Fact]
    public void Session_is_active_only_before_its_expiry()
    {
        var session = new Session(Guid.NewGuid(), Guid.NewGuid(), "hash", Now, Now.AddHours(12));

        Assert.True(session.IsActiveAt(Now.AddHours(11)));
        Assert.False(session.IsActiveAt(Now.AddHours(12)));
    }

    [Fact]
    public void Session_cannot_expire_before_it_is_created()
    {
        Assert.Throws<ArgumentException>(() => new Session(Guid.NewGuid(), Guid.NewGuid(), "hash", Now, Now));
    }
}
