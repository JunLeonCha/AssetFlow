using AssetFlow.Domain.Notifications;

namespace AssetFlow.Domain.Tests.Notifications;

public class NotificationTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_new_notification_is_unread()
    {
        var notification = Notification.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), NotificationKind.LoanStarted, "Prêté.", "k", Now);

        Assert.False(notification.IsRead);
    }

    [Fact]
    public void Marking_read_keeps_the_first_reading_date()  // idempotent
    {
        var notification = Notification.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), NotificationKind.LoanStarted, "Prêté.", "k", Now);

        notification.MarkRead(Now);
        notification.MarkRead(Now.AddHours(2));

        Assert.True(notification.IsRead);
        Assert.Equal(Now, notification.ReadAt);
    }

    [Fact]
    public void A_message_longer_than_the_column_is_refused()
    {
        Assert.Throws<ArgumentException>(() => Notification.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            NotificationKind.LoanStarted,
            new string('x', Notification.MaxMessageLength + 1),
            "k",
            Now));
    }
}
