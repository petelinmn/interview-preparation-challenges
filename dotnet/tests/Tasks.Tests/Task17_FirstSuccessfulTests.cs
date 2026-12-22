using Tasks.Task17_FirstSuccess;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task17_FirstSuccessfulTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    private static TaskCompletionSource<int> Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidArguments_Throw()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => FirstSuccessful.GetAsync<int>(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => FirstSuccessful.GetAsync<int>([]));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReturnsFastest_AndCancelsOthers()
    {
        var slow = Gate();
        var fast = Gate();
        CancellationToken slowToken = default;

        var task = FirstSuccessful.GetAsync<int>(
        [
            ct => { slowToken = ct; return slow.Task; },
            _ => fast.Task,
        ]);
        fast.SetResult(2);

        Assert.Equal(2, await task.WaitAsync(Short));
        Assert.True(slowToken.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedSources_AreSkipped()
    {
        var good = Gate();
        var task = FirstSuccessful.GetAsync<int>(
        [
            _ => throw new IOException("sync"),
            _ => Task.FromException<int>(new IOException("async")),
            _ => good.Task,
        ]);

        Assert.False(task.IsCompleted);
        good.SetResult(3);

        Assert.Equal(3, await task.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllFail_ThrowsAggregateWithAllErrors()
    {
        var task = FirstSuccessful.GetAsync<int>(
        [
            _ => throw new FormatException(),
            _ => Task.FromException<int>(new IOException()),
        ]);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => task.WaitAsync(Short));

        Assert.Equal(2, ex.InnerExceptions.Count);
        Assert.Contains(ex.InnerExceptions, e => e is FormatException);
        Assert.Contains(ex.InnerExceptions, e => e is IOException);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_DoesNotWaitForSourcesIgnoringToken()
    {
        using var cts = new CancellationTokenSource();
        var never = Gate();
        var task = FirstSuccessful.GetAsync<int>([_ => never.Task], cts.Token);

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceledToken_DoesNotStartSources()
    {
        var calls = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => FirstSuccessful.GetAsync<int>(
            [_ => Task.FromResult(++calls)], new CancellationToken(canceled: true)));

        Assert.Equal(0, calls);
    }
}
