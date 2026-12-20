using Tasks.Task15_Retry;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task15_RetryTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);
    private static readonly Func<TimeSpan, CancellationToken, Task> NoDelay = (_, _) => Task.CompletedTask;

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidArguments_Throw()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            Retry.ExecuteAsync<int>(null!, 1, Second));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            Retry.ExecuteAsync(_ => Task.FromResult(1), 0, Second));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            Retry.ExecuteAsync(_ => Task.FromResult(1), 1, -Second));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FirstSuccess_ReturnsWithoutDelay()
    {
        var delays = 0;

        var result = await Retry.ExecuteAsync(
            _ => Task.FromResult(42), 3, Second,
            delayAsync: (_, _) => { delays++; return Task.CompletedTask; });

        Assert.Equal(42, result);
        Assert.Equal(0, delays);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RetriesUntilSuccess_WithDoublingDelays()
    {
        var calls = 0;
        var delays = new List<TimeSpan>();

        var result = await Retry.ExecuteAsync(
            _ => ++calls < 4 ? throw new IOException() : Task.FromResult(calls),
            5, Second,
            delayAsync: (d, _) => { delays.Add(d); return Task.CompletedTask; });

        Assert.Equal(4, result);
        Assert.Equal([Second, 2 * Second, 4 * Second], delays);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllAttemptsFail_ThrowsLastException()
    {
        var calls = 0;
        var delays = 0;

        var ex = await Assert.ThrowsAsync<IOException>(() => Retry.ExecuteAsync<int>(
            async _ =>
            {
                await Task.Yield();
                throw new IOException($"attempt {++calls}");
            },
            3, Second,
            delayAsync: (_, _) => { delays++; return Task.CompletedTask; }));

        Assert.Equal("attempt 3", ex.Message);
        Assert.Equal(3, calls);
        Assert.Equal(2, delays);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ShouldRetryFalse_StopsImmediately()
    {
        var calls = 0;

        await Assert.ThrowsAsync<ArgumentException>(() => Retry.ExecuteAsync<int>(
            _ => { calls++; throw new ArgumentException("bad request"); },
            5, Second,
            shouldRetry: e => e is IOException,
            delayAsync: NoDelay));

        Assert.Equal(1, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Timeout_WithoutCancellation_IsRetried()
    {
        var calls = 0;

        var result = await Retry.ExecuteAsync(
            _ => ++calls == 1
                ? Task.FromException<int>(new TaskCanceledException())
                : Task.FromResult(7),
            2, Second, delayAsync: NoDelay);

        Assert.Equal(7, result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancellationInsideAction_IsNotRetried()
    {
        using var cts = new CancellationTokenSource();
        var calls = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Retry.ExecuteAsync<int>(
            ct =>
            {
                calls++;
                cts.Cancel();
                ct.ThrowIfCancellationRequested();
                return Task.FromResult(0);
            },
            5, Second, delayAsync: NoDelay, cancellationToken: cts.Token));

        Assert.Equal(1, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancellationDuringRealDelay_Stops()
    {
        using var cts = new CancellationTokenSource();
        var task = Retry.ExecuteAsync<int>(
            _ => throw new IOException(), 3, TimeSpan.FromMinutes(1), cancellationToken: cts.Token);

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WaitAsync(TestWait.Short));
    }
}
