using Tasks.Task14_ParallelFetch;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task14_ParallelFetcherTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    [Fact(Timeout = TimeoutMs)]
    public async Task NullArguments_Throw()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            ParallelFetcher.FetchAllAsync(null!, (u, _) => Task.FromResult(u)));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            ParallelFetcher.FetchAllAsync(["a"], null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyInput_ReturnsEmpty()
    {
        var results = await ParallelFetcher.FetchAllAsync([], (u, _) => Task.FromResult(u));

        Assert.Empty(results);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllStartedAtOnce_ResultsKeepInputOrder()
    {
        var gates = new[] { "a", "b", "c" }.ToDictionary(
            u => u,
            _ => new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously));
        var started = 0;

        var all = ParallelFetcher.FetchAllAsync(["a", "b", "c"], (url, _) =>
        {
            Interlocked.Increment(ref started);
            return gates[url].Task;
        });

        await TestWait.Until(() => Volatile.Read(ref started) == 3, "not all fetches started in parallel");

        gates["c"].SetResult("C");
        gates["b"].SetResult("B");
        gates["a"].SetResult("A");
        var results = await all.WaitAsync(Short);

        Assert.Equal(["a", "b", "c"], results.Select(r => r.Url));
        Assert.Equal(["A", "B", "C"], results.Select(r => r.Content));
        Assert.All(results, r => Assert.True(r.IsSuccess));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Errors_AreReportedPerUrl()
    {
        var results = await ParallelFetcher.FetchAllAsync(["ok", "sync", "async", "timeout"], (url, _) => url switch
        {
            "sync" => throw new FormatException(),
            "async" => Task.FromException<string>(new InvalidOperationException()),
            "timeout" => Task.FromException<string>(new TaskCanceledException()),
            _ => Task.FromResult("data"),
        });

        Assert.Equal("data", results[0].Content);
        Assert.Null(results[0].Error);
        Assert.IsType<FormatException>(results[1].Error);
        Assert.IsType<InvalidOperationException>(results[2].Error);
        Assert.IsType<TaskCanceledException>(results[3].Error);
        Assert.False(results[1].IsSuccess);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Urls_AreEnumeratedOnce()
    {
        var enumerations = 0;
        var calls = 0;

        IEnumerable<string> Urls()
        {
            enumerations++;
            yield return "a";
            yield return "a";
        }

        var results = await ParallelFetcher.FetchAllAsync(Urls(), (u, _) =>
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(u);
        });

        Assert.Equal(2, results.Count);
        Assert.Equal(1, enumerations);
        Assert.Equal(2, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceledToken_DoesNotCallFetch()
    {
        var calls = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ParallelFetcher.FetchAllAsync(
            ["a"],
            (u, _) => { calls++; return Task.FromResult(u); },
            new CancellationToken(canceled: true)));

        Assert.Equal(0, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_ReachesFetch_AndThrows()
    {
        using var cts = new CancellationTokenSource();
        var all = ParallelFetcher.FetchAllAsync(
            ["a", "b"],
            async (u, ct) => { await Task.Delay(Timeout.Infinite, ct); return u; },
            cts.Token);

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => all.WaitAsync(Short));
    }
}
