using Tasks.InterviewTasks.Task120_Hedging;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task120_HedgedClientTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Hedge = TimeSpan.FromMilliseconds(50);

    private sealed class ControlledReplica : IReplica
    {
        public readonly TaskCompletionSource<string> Response = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public volatile int Calls;
        public CancellationToken Token;
        public bool ObserveToken = true;
        public Exception? SyncError;

        public Task<string> Get(string key, CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            Calls++;
            if (SyncError is not null) throw SyncError;
            return ObserveToken ? Response.Task.WaitAsync(cancellationToken) : Response.Task;
        }
    }

    private static ControlledReplica[] Replicas(int count) =>
        Enumerable.Range(0, count).Select(_ => new ControlledReplica()).ToArray();

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new HedgedClient(null!, Hedge));
        Assert.Throws<ArgumentException>(() => new HedgedClient([], Hedge));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HedgedClient(Replicas(1), TimeSpan.Zero));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyKey_Throws()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => new HedgedClient(Replicas(1), Hedge).GetAsync(""));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FastPrimary_NoHedge()
    {
        var replicas = Replicas(2);
        var delay = new ManualDelay();
        var client = new HedgedClient(replicas, Hedge, delay.Delay);

        var task = client.GetAsync("k");
        replicas[0].Response.SetResult("v0");

        Assert.Equal("v0", await task);
        Assert.Equal(0, replicas[1].Calls);
        Assert.Equal(1, delay.Count);
        Assert.Equal(Hedge, delay.Duration(0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SlowPrimary_HedgesToSecond_SecondWins_PrimaryCancelled()
    {
        var replicas = Replicas(2);
        var delay = new ManualDelay();
        var task = new HedgedClient(replicas, Hedge, delay.Delay).GetAsync("k");

        Assert.Equal(1, replicas[0].Calls);
        Assert.Equal(0, replicas[1].Calls);

        delay.Fire(0);
        await TestWait.Until(() => replicas[1].Calls == 1);
        Assert.Equal(1, delay.Count); // Реплик больше нет — новой паузы нет.

        replicas[1].Response.SetResult("v1");
        Assert.Equal("v1", await task);
        Assert.True(replicas[0].Token.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Hedge_DoesNotCancelPrimary_PrimaryCanStillWin()
    {
        var replicas = Replicas(2);
        var delay = new ManualDelay();
        var task = new HedgedClient(replicas, Hedge, delay.Delay).GetAsync("k");

        delay.Fire(0);
        await TestWait.Until(() => replicas[1].Calls == 1);
        Assert.False(replicas[0].Token.IsCancellationRequested);

        replicas[0].Response.SetResult("v0");
        Assert.Equal("v0", await task);
        Assert.True(replicas[1].Token.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task HedgesOneByOne_EachAfterItsDelay()
    {
        var replicas = Replicas(3);
        var delay = new ManualDelay();
        var task = new HedgedClient(replicas, Hedge, delay.Delay).GetAsync("k");

        delay.Fire(0);
        await TestWait.Until(() => replicas[1].Calls == 1);
        Assert.Equal(0, replicas[2].Calls);

        await TestWait.Until(() => delay.Count == 2);
        delay.Fire(1);
        await TestWait.Until(() => replicas[2].Calls == 1);

        replicas[2].Response.SetResult("v2");
        Assert.Equal("v2", await task);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EarlyFailure_StartsNextImmediately_AndRestartsDelay()
    {
        var replicas = Replicas(3);
        var delay = new ManualDelay();
        var task = new HedgedClient(replicas, Hedge, delay.Delay).GetAsync("k");

        replicas[0].Response.SetException(new IOException("down"));
        await TestWait.Until(() => replicas[1].Calls == 1);
        Assert.Equal(0, replicas[2].Calls);

        await TestWait.Until(() => delay.Count == 2);
        delay.Fire(0); // Старая пауза отменена, её срабатывание ничего не запускает.
        await Task.Delay(50);
        Assert.Equal(0, replicas[2].Calls);

        delay.Fire(1);
        await TestWait.Until(() => replicas[2].Calls == 1);

        replicas[1].Response.SetResult("v1");
        Assert.Equal("v1", await task);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SynchronousThrow_IsTreatedAsFailure()
    {
        var replicas = Replicas(2);
        replicas[0].SyncError = new InvalidOperationException("sync");
        var delay = new ManualDelay();

        var task = new HedgedClient(replicas, Hedge, delay.Delay).GetAsync("k");
        await TestWait.Until(() => replicas[1].Calls == 1);

        replicas[1].Response.SetResult("v1");
        Assert.Equal("v1", await task);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllFail_AggregateInReplicaOrder()
    {
        var replicas = Replicas(3);
        var delay = new ManualDelay();
        var task = new HedgedClient(replicas, Hedge, delay.Delay).GetAsync("k");

        delay.Fire(0);
        await TestWait.Until(() => replicas[1].Calls == 1);
        await TestWait.Until(() => delay.Count == 2);
        delay.Fire(1);
        await TestWait.Until(() => replicas[2].Calls == 1);

        replicas[2].Response.SetException(new IOException("e2"));
        replicas[0].Response.SetException(new IOException("e0"));
        await Task.Delay(20);
        replicas[1].Response.SetException(new IOException("e1"));

        var ex = await Assert.ThrowsAsync<AggregateException>(() => task);
        Assert.Equal(["e0", "e1", "e2"], ex.InnerExceptions.Select(e => e.Message));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SingleReplicaFails_AggregateWithOne()
    {
        var replicas = Replicas(1);
        var task = new HedgedClient(replicas, Hedge, new ManualDelay().Delay).GetAsync("k");
        replicas[0].Response.SetException(new IOException("e0"));

        var ex = await Assert.ThrowsAsync<AggregateException>(() => task);
        Assert.IsType<IOException>(Assert.Single(ex.InnerExceptions));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Success_CancelsPendingDelay()
    {
        var replicas = Replicas(3);
        CancellationToken delayToken = default;
        var task = new HedgedClient(replicas, Hedge, (_, ct) =>
        {
            delayToken = ct;
            return Task.Delay(Timeout.Infinite, ct);
        }).GetAsync("k");

        replicas[0].Response.SetResult("v0");
        Assert.Equal("v0", await task);
        Assert.True(delayToken.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancellation_ReturnsImmediately_EvenIfReplicasIgnoreToken()
    {
        var replicas = Replicas(2);
        replicas[0].ObserveToken = false;
        using var cts = new CancellationTokenSource();
        var task = new HedgedClient(replicas, Hedge, new ManualDelay().Delay).GetAsync("k", cts.Token);

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task).WaitAsync(TestWait.Short);
        Assert.True(replicas[0].Token.IsCancellationRequested);
        Assert.Equal(0, replicas[1].Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task LoserFailure_IsNotUnobserved()
    {
        var unobserved = 0;
        EventHandler<UnobservedTaskExceptionEventArgs> handler = (_, e) =>
        {
            if (e.Exception.InnerExceptions.Any(x => x.Message == "loser-120"))
                Interlocked.Increment(ref unobserved);
        };
        TaskScheduler.UnobservedTaskException += handler;
        try
        {
            await RunWithFailingLoser();
            for (var i = 0; i < 3; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                await Task.Delay(20);
            }
            Assert.Equal(0, unobserved);
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= handler;
        }
    }

    private static async Task RunWithFailingLoser()
    {
        var replicas = Replicas(2);
        replicas[0].ObserveToken = false;
        var delay = new ManualDelay();
        var task = new HedgedClient(replicas, Hedge, delay.Delay).GetAsync("k");

        delay.Fire(0);
        await TestWait.Until(() => replicas[1].Calls == 1);
        replicas[1].Response.SetResult("v1");
        await task;

        replicas[0].Response.SetException(new IOException("loser-120"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task WorksWithRealDelay()
    {
        var replicas = Replicas(2);
        var task = new HedgedClient(replicas, Hedge).GetAsync("k");

        await TestWait.Until(() => replicas[1].Calls == 1);
        replicas[1].Response.SetResult("v1");
        Assert.Equal("v1", await task);
    }
}
