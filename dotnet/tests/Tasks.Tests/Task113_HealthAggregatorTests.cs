using System.Diagnostics;
using Tasks.InterviewTasks.Task113_HealthChecks;

namespace Tasks.Tests;

public class Task113_HealthAggregatorTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromMilliseconds(200);

    private sealed class FakeCheck(string name, bool critical, Func<CancellationToken, Task<bool>> handler) : IHealthCheck
    {
        public int Calls;
        public CancellationToken LastToken;
        public string Name => name;
        public bool IsCritical => critical;

        public Task<bool> Check(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            LastToken = cancellationToken;
            return handler(cancellationToken);
        }
    }

    private static FakeCheck Ok(string name, bool critical = true) => new(name, critical, _ => Task.FromResult(true));
    private static FakeCheck Bad(string name, bool critical = true) => new(name, critical, _ => Task.FromResult(false));
    private static FakeCheck Throws(string name, bool critical = true) =>
        new(name, critical, _ => Task.FromException<bool>(new InvalidOperationException("down")));
    private static FakeCheck Hangs(string name, bool critical = true) =>
        new(name, critical, _ => new TaskCompletionSource<bool>().Task);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new HealthAggregator(null!, CheckTimeout));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealthAggregator([Ok("db")], TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealthAggregator([Ok("db")], TimeSpan.FromSeconds(-1)));
        Assert.Throws<ArgumentException>(() => new HealthAggregator([Ok("db"), Ok("db")], CheckTimeout));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NoChecks_Healthy()
    {
        var report = await new HealthAggregator([], CheckTimeout).CheckAsync();
        Assert.Equal(HealthStatus.Healthy, report.Status);
        Assert.Empty(report.Entries);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllHealthy()
    {
        var report = await new HealthAggregator([Ok("db"), Ok("cache", critical: false)], CheckTimeout).CheckAsync();

        Assert.Equal(HealthStatus.Healthy, report.Status);
        Assert.Equal([new HealthEntry("db", CheckOutcome.Healthy), new HealthEntry("cache", CheckOutcome.Healthy)], report.Entries);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NonCriticalFailure_Degraded()
    {
        var report = await new HealthAggregator([Ok("db"), Bad("cache", critical: false)], CheckTimeout).CheckAsync();

        Assert.Equal(HealthStatus.Degraded, report.Status);
        Assert.Equal(CheckOutcome.Failed, report.Entries[1].Outcome);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CriticalFailure_Unhealthy()
    {
        var report = await new HealthAggregator([Bad("cache", critical: false), Bad("db")], CheckTimeout).CheckAsync();
        Assert.Equal(HealthStatus.Unhealthy, report.Status);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Exception_IsFailed()
    {
        var report = await new HealthAggregator([Throws("db")], CheckTimeout).CheckAsync();

        Assert.Equal(HealthStatus.Unhealthy, report.Status);
        Assert.Equal(CheckOutcome.Failed, report.Entries.Single().Outcome);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SynchronousException_IsFailed()
    {
        var sync = new FakeCheck("db", false, _ => throw new InvalidOperationException("sync"));
        var report = await new HealthAggregator([sync, Ok("cache")], CheckTimeout).CheckAsync();

        Assert.Equal(HealthStatus.Degraded, report.Status);
        Assert.Equal(CheckOutcome.Failed, report.Entries[0].Outcome);
        Assert.Equal(CheckOutcome.Healthy, report.Entries[1].Outcome);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task HangingCheck_IgnoringToken_TimesOut()
    {
        var sw = Stopwatch.StartNew();
        var report = await new HealthAggregator([Hangs("queue", critical: false), Ok("db")], CheckTimeout).CheckAsync();
        sw.Stop();

        Assert.Equal(HealthStatus.Degraded, report.Status);
        Assert.Equal(CheckOutcome.TimedOut, report.Entries[0].Outcome);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(3), $"took {sw.Elapsed}");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CheckReceivesToken_ThatIsCancelledOnTimeout()
    {
        var observed = new FakeCheck("db", true, async ct =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return true;
        });

        var report = await new HealthAggregator([observed], CheckTimeout).CheckAsync();

        Assert.Equal(CheckOutcome.TimedOut, report.Entries.Single().Outcome);
        Assert.True(observed.LastToken.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ChecksRunInParallel()
    {
        var running = 0;
        var maxRunning = 0;
        FakeCheck Slow(string name) => new(name, true, async _ =>
        {
            var now = Interlocked.Increment(ref running);
            lock (this) maxRunning = Math.Max(maxRunning, now);
            await Task.Delay(50);
            Interlocked.Decrement(ref running);
            return true;
        });

        var aggregator = new HealthAggregator([Slow("a"), Slow("b"), Slow("c"), Slow("d")], TimeSpan.FromSeconds(5));
        var report = await aggregator.CheckAsync();

        Assert.Equal(HealthStatus.Healthy, report.Status);
        Assert.Equal(4, maxRunning);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EntriesKeepRegistrationOrder()
    {
        var fast = Ok("fast");
        var slow = new FakeCheck("slow", true, async _ => { await Task.Delay(50); return true; });

        var report = await new HealthAggregator([slow, fast], TimeSpan.FromSeconds(5)).CheckAsync();
        Assert.Equal(["slow", "fast"], report.Entries.Select(e => e.Name));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancellation_Throws_NotTimedOut()
    {
        using var cts = new CancellationTokenSource();
        var check = new FakeCheck("db", true, async ct =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return true;
        });

        var task = new HealthAggregator([check], TimeSpan.FromSeconds(30)).CheckAsync(cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancellation_WithCheckIgnoringToken_StillThrows()
    {
        using var cts = new CancellationTokenSource();
        var task = new HealthAggregator([Hangs("db")], TimeSpan.FromSeconds(30)).CheckAsync(cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CanBeCalledRepeatedly()
    {
        var check = Ok("db");
        var aggregator = new HealthAggregator([check], CheckTimeout);

        await aggregator.CheckAsync();
        await aggregator.CheckAsync();

        Assert.Equal(2, check.Calls);
    }
}
