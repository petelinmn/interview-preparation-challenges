using Tasks.Task26_Timeout;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task26_WithTimeoutTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;
    private static readonly TimeSpan Long = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Tiny = TimeSpan.FromMilliseconds(50);

    private static TaskCompletionSource<int> Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidArguments_Throw()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => WithTimeout.RunAsync<int>(null!, Long));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => WithTimeout.RunAsync(_ => Task.FromResult(1), TimeSpan.Zero));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FastOperation_ReturnsResult() =>
        Assert.Equal(5, await WithTimeout.RunAsync(async _ => { await Task.Yield(); return 5; }, Long));

    [Fact(Timeout = TimeoutMs)]
    public async Task OperationErrors_ArePropagated()
    {
        await Assert.ThrowsAsync<FormatException>(
            () => WithTimeout.RunAsync<int>(_ => throw new FormatException(), Long));
        await Assert.ThrowsAsync<IOException>(
            () => WithTimeout.RunAsync(_ => Task.FromException<int>(new IOException()), Long));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SlowOperation_TimesOut_AndIsCanceled()
    {
        var never = Gate();
        CancellationToken seen = default;

        var run = WithTimeout.RunAsync<int>(ct => { seen = ct; return never.Task; }, Tiny);

        await Assert.ThrowsAsync<TimeoutException>(() => run.WaitAsync(Short));
        Assert.True(seen.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancellation_IsNotATimeout()
    {
        using var cts = new CancellationTokenSource();
        var never = Gate();
        CancellationToken seen = default;
        var run = WithTimeout.RunAsync<int>(ct => { seen = ct; return never.Task; }, Long, cts.Token);

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Short));
        Assert.True(seen.IsCancellationRequested);
    }
}
