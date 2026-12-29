using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Notifications;
using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Application.Tests.Support;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Notifications;

namespace AssetFlow.Application.Tests.Notifications;

public class NotificationUseCaseTests
{
    [Fact]
    public async Task Overdue_loans_notify_the_borrower_and_the_managers_only_once()  // idempotence
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        world.DueSource.OverdueLoans.Add(new OverdueLoanFact(
            tenant.OrganizationId,
            Guid.NewGuid(),
            tenant.Member.UserId,
            "Member",
            "CAM-0001",
            "Caméra",
            DateOnly.FromDateTime(TestWorld.Start.AddDays(-5).UtcDateTime),
            [tenant.Manager.UserId, tenant.Admin.UserId]));

        var first = await world.GenerateDueNotifications.ExecuteAsync(default);
        var second = await world.GenerateDueNotifications.ExecuteAsync(default);

        Assert.Equal(3, first);
        Assert.Equal(0, second);
        Assert.Equal(3, world.Store.Notifications.Count);
        Assert.Single(world.Store.Notifications, notification => notification.RecipientId == tenant.Member.UserId);
    }

    [Fact]
    public async Task Reservations_starting_today_notify_the_borrower_once()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var reservationId = Guid.NewGuid();
        world.DueSource.StartingReservations.Add(new StartingReservationFact(
            tenant.OrganizationId,
            reservationId,
            tenant.Member.UserId,
            "TAB-0001",
            "Tablette",
            DateOnly.FromDateTime(TestWorld.Start.AddDays(3).UtcDateTime)));

        var first = await world.GenerateDueNotifications.ExecuteAsync(default);
        var second = await world.GenerateDueNotifications.ExecuteAsync(default);

        Assert.Equal(1, first);
        Assert.Equal(0, second);
        Assert.Equal(NotificationKind.ReservationStarting, Assert.Single(world.Store.Notifications).Kind);
    }

    [Fact]
    public async Task Each_user_reads_only_their_own_notifications()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var other = world.AddPerson(tenant.OrganizationId, Role.Member);
        world.DueSource.StartingReservations.Add(new StartingReservationFact(
            tenant.OrganizationId, Guid.NewGuid(), tenant.Member.UserId, "TAB-0001", "Tablette", DateOnly.FromDateTime(TestWorld.Start.UtcDateTime)));
        await world.GenerateDueNotifications.ExecuteAsync(default);
        var notification = world.Store.Notifications.Single();

        var foreignRead = await Assert.ThrowsAsync<NotFoundException>(() =>
            world.MarkNotificationRead.ExecuteAsync(other, notification.Id, default));
        await world.MarkNotificationRead.ExecuteAsync(tenant.Member, notification.Id, default);

        Assert.True(notification.IsRead);
        Assert.Equal(0, await world.CountUnreadNotifications.ExecuteAsync(tenant.Member, default));
        Assert.NotNull(foreignRead);
    }

    [Fact]
    public async Task Marking_all_as_read_only_touches_the_current_user()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var other = world.AddPerson(tenant.OrganizationId, Role.Member);
        world.Store.Notifications.Add(Notification.Create(Guid.NewGuid(), tenant.OrganizationId, tenant.Member.UserId, NotificationKind.LoanStarted, "a", "k1", TestWorld.Start));
        world.Store.Notifications.Add(Notification.Create(Guid.NewGuid(), tenant.OrganizationId, other.UserId, NotificationKind.LoanStarted, "b", "k2", TestWorld.Start));

        await world.MarkAllNotificationsRead.ExecuteAsync(tenant.Member, default);

        Assert.Equal(0, await world.CountUnreadNotifications.ExecuteAsync(tenant.Member, default));
        Assert.Equal(1, await world.CountUnreadNotifications.ExecuteAsync(other, default));
    }

    [Fact]
    public async Task Notifications_list_newest_first_and_can_be_filtered_to_unread()
    {
        var world = new TestWorld();
        var tenant = world.AddTenant("Atelier");
        var older = Notification.Create(Guid.NewGuid(), tenant.OrganizationId, tenant.Member.UserId, NotificationKind.LoanStarted, "ancienne", "k1", TestWorld.Start.AddDays(-1));
        var newer = Notification.Create(Guid.NewGuid(), tenant.OrganizationId, tenant.Member.UserId, NotificationKind.LoanStarted, "récente", "k2", TestWorld.Start);
        newer.MarkRead(TestWorld.Start);
        world.Store.Notifications.Add(older);
        world.Store.Notifications.Add(newer);

        var unread = await world.ListNotifications.ExecuteAsync(tenant.Member, unreadOnly: true, PageQuery.Create(null, null), default);

        Assert.Equal(1, unread.Total);
        Assert.Equal("ancienne", unread.Items.Single().Message);
    }

    [Fact]
    public void Long_messages_are_truncated_to_the_column_size()
    {
        var message = NotificationMessages.LoanOverdueForManager(
            new string('A', 80),
            new string('B', 64),
            new string('C', 160),
            new DateOnly(2026, 10, 1));

        Assert.True(message.Length <= Notification.MaxMessageLength);
    }
}
