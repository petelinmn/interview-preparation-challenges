using Tasks.InterviewTasks.Task101_NotificationFallback;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task101_NotificationRouterTests
{
    private const int TimeoutMs = 10_000;

    private sealed class FakeChannel(Channel kind, List<Channel> log, Func<CancellationToken, Task>? handler = null)
        : INotificationChannel
    {
        public Channel Kind => kind;
        public CancellationToken LastToken;

        public Task Send(long userId, string text, CancellationToken cancellationToken)
        {
            lock (log) log.Add(kind);
            LastToken = cancellationToken;
            return handler?.Invoke(cancellationToken) ?? Task.CompletedTask;
        }
    }

    private sealed class FakeSettings(Func<Task<IReadOnlyList<Channel>>> handler) : IUserSettings
    {
        public Task<IReadOnlyList<Channel>> GetPreferredChannels(long userId) => handler();
    }

    private static FakeSettings Prefers(params Channel[] order) =>
        new(() => Task.FromResult<IReadOnlyList<Channel>>(order));

    private static Func<CancellationToken, Task> Fails => _ => Task.FromException(new HttpRequestException());

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var log = new List<Channel>();
        Assert.Throws<ArgumentNullException>(() => new NotificationRouter(null!, Prefers()));
        Assert.Throws<ArgumentNullException>(() => new NotificationRouter([], null!));
        Assert.Throws<ArgumentException>(() => new NotificationRouter(
            [new FakeChannel(Channel.Sms, log), new FakeChannel(Channel.Sms, log)], Prefers()));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyText_Throws()
    {
        var router = new NotificationRouter([], Prefers());

        await Assert.ThrowsAnyAsync<ArgumentException>(() => router.NotifyAsync(1, ""));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => router.NotifyAsync(1, null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UsesPreferredOrder_StopsAtFirstSuccess()
    {
        var log = new List<Channel>();
        var router = new NotificationRouter(
            [new FakeChannel(Channel.Push, log), new FakeChannel(Channel.Sms, log), new FakeChannel(Channel.Email, log)],
            Prefers(Channel.Email, Channel.Push));

        var result = await router.NotifyAsync(1, "code 1234");

        Assert.Equal(Channel.Email, result.DeliveredVia);
        Assert.Empty(result.FailedChannels);
        Assert.Equal([Channel.Email], log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedChannels_FallBackToNext()
    {
        var log = new List<Channel>();
        var router = new NotificationRouter(
            [
                new FakeChannel(Channel.Push, log, Fails),
                new FakeChannel(Channel.Sms, log, _ => throw new InvalidOperationException()),
                new FakeChannel(Channel.Email, log),
            ],
            Prefers(Channel.Push, Channel.Sms, Channel.Email));

        var result = await router.NotifyAsync(1, "hi");

        Assert.Equal(Channel.Email, result.DeliveredVia);
        Assert.Equal([Channel.Push, Channel.Sms], result.FailedChannels);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ChannelsAreTriedOneAtATime()
    {
        var log = new List<Channel>();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var router = new NotificationRouter(
            [new FakeChannel(Channel.Push, log, _ => gate.Task), new FakeChannel(Channel.Sms, log)],
            Prefers(Channel.Push, Channel.Sms));

        var run = router.NotifyAsync(1, "hi");
        await TestWait.Until(() => { lock (log) return log.Count == 1; });
        await Task.Delay(50);
        lock (log) Assert.Equal([Channel.Push], log);

        gate.SetException(new TimeoutException());
        var result = await run.WaitAsync(TestWait.Short);

        Assert.Equal(Channel.Sms, result.DeliveredVia);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllFailed_ReturnsNull_NoException()
    {
        var log = new List<Channel>();
        var router = new NotificationRouter(
            [new FakeChannel(Channel.Push, log, Fails), new FakeChannel(Channel.Sms, log, Fails)],
            Prefers(Channel.Sms, Channel.Push));

        var result = await router.NotifyAsync(1, "hi");

        Assert.Null(result.DeliveredVia);
        Assert.Equal([Channel.Sms, Channel.Push], result.FailedChannels);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Duplicates_TriedOnce_MissingImplementation_Skipped()
    {
        var log = new List<Channel>();
        var router = new NotificationRouter(
            [new FakeChannel(Channel.Sms, log, Fails), new FakeChannel(Channel.Push, log, Fails)],
            Prefers(Channel.Sms, Channel.Email, Channel.Sms, Channel.Push));

        var result = await router.NotifyAsync(1, "hi");

        Assert.Equal([Channel.Sms, Channel.Push], log);
        Assert.Equal([Channel.Sms, Channel.Push], result.FailedChannels);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("empty")]
    [InlineData("async")]
    [InlineData("sync")]
    public async Task NoPreferencesOrSettingsFailure_UsesDefaultOrder(string kind)
    {
        var log = new List<Channel>();
        var settings = new FakeSettings(() => kind switch
        {
            "empty" => Task.FromResult<IReadOnlyList<Channel>>([]),
            "async" => Task.FromException<IReadOnlyList<Channel>>(new HttpRequestException()),
            _ => throw new InvalidOperationException(),
        });
        var router = new NotificationRouter(
            [new FakeChannel(Channel.Email, log), new FakeChannel(Channel.Sms, log), new FakeChannel(Channel.Push, log, Fails)],
            settings);

        var result = await router.NotifyAsync(1, "hi");

        Assert.Equal([Channel.Push, Channel.Sms], log);
        Assert.Equal(Channel.Sms, result.DeliveredVia);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_IsNotAFailure_AndStopsFallback()
    {
        var log = new List<Channel>();
        using var cts = new CancellationTokenSource();
        var push = new FakeChannel(Channel.Push, log, ct => Task.Delay(Timeout.Infinite, ct));
        var router = new NotificationRouter([push, new FakeChannel(Channel.Sms, log)], Prefers(Channel.Push, Channel.Sms));

        var run = router.NotifyAsync(1, "hi", cts.Token);
        await TestWait.Until(() => { lock (log) return log.Count == 1; });
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TestWait.Short));
        Assert.Equal([Channel.Push], log);
        Assert.Equal(cts.Token, push.LastToken);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceled_NoChannelCalled()
    {
        var log = new List<Channel>();
        var router = new NotificationRouter([new FakeChannel(Channel.Push, log)], Prefers(Channel.Push));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            router.NotifyAsync(1, "hi", new CancellationToken(canceled: true)));
        Assert.Empty(log);
    }
}
