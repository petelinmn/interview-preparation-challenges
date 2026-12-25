using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shop.Notification.Features;

namespace Shop.UnitTests.Notification;

public class NotificationLogTests
{
    private static NotificationLog New(FakeTimeProvider? time = null) =>
        new(time ?? new FakeTimeProvider(), NullLogger<NotificationLog>.Instance);

    [Fact]
    public void Send_StoresPerUser_WithTime()
    {
        var time = new FakeTimeProvider(DateTimeOffset.Parse("2026-02-02T08:00:00Z"));
        var log = New(time);
        var alice = Guid.NewGuid();

        Assert.True(log.Send(Guid.NewGuid(), alice, Guid.NewGuid(), "s", "b"));
        log.Send(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "other", "b");

        var mine = Assert.Single(log.ForUser(alice));
        Assert.Equal("s", mine.Subject);
        Assert.Equal(time.GetUtcNow(), mine.SentAt);
    }

    [Fact]
    public void SameMessageId_IsSentOnce()
    {
        var log = New();
        var user = Guid.NewGuid();
        var id = Guid.NewGuid();

        Assert.True(log.Send(id, user, Guid.NewGuid(), "s", "b"));
        Assert.False(log.Send(id, user, Guid.NewGuid(), "s", "b"));

        Assert.Single(log.ForUser(user));
    }

    [Fact]
    public void Capacity_IsBounded_AndOldestIdsForgotten()
    {
        var log = New();
        var user = Guid.NewGuid();
        var first = Guid.NewGuid();
        log.Send(first, user, Guid.NewGuid(), "first", "b");

        for (var i = 0; i < NotificationLog.Capacity; i++)
            log.Send(Guid.NewGuid(), user, Guid.NewGuid(), "n" + i, "b");

        Assert.Equal(NotificationLog.Capacity, log.ForUser(user).Count);
        Assert.DoesNotContain(log.ForUser(user), n => n.Subject == "first");
        Assert.True(log.Send(first, user, Guid.NewGuid(), "again", "b"));   // забытый идентификатор можно принять заново
    }

    [Fact]
    public void ConcurrentSends_AreSafe()
    {
        var log = New();
        var user = Guid.NewGuid();
        Parallel.For(0, 500, _ => log.Send(Guid.NewGuid(), user, Guid.NewGuid(), "s", "b"));
        Assert.Equal(500, log.ForUser(user).Count);
    }
}
