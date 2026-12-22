using System.Diagnostics;
using Tasks.InterviewTasks.Task117_ShardSearch;

namespace Tasks.Tests;

public class Task117_SearchServiceTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan ShardTimeout = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

    private sealed class FakeShard(string name, Func<string, int, CancellationToken, Task<IReadOnlyList<SearchHit>>> handler) : ISearchShard
    {
        public readonly List<(string Query, int Limit)> Calls = new();
        public CancellationToken LastToken;
        public string Name => name;

        public Task<IReadOnlyList<SearchHit>> Search(string query, int limit, CancellationToken cancellationToken)
        {
            lock (Calls) Calls.Add((query, limit));
            LastToken = cancellationToken;
            return handler(query, limit, cancellationToken);
        }
    }

    private static FakeShard Returns(string name, params (string Id, double Score)[] hits) =>
        new(name, (_, _, _) => Task.FromResult<IReadOnlyList<SearchHit>>(hits.Select(h => new SearchHit(h.Id, h.Score)).ToList()));

    private static FakeShard Fails(string name) =>
        new(name, (_, _, _) => Task.FromException<IReadOnlyList<SearchHit>>(new IOException("down")));

    private static FakeShard Hangs(string name) =>
        new(name, (_, _, _) => new TaskCompletionSource<IReadOnlyList<SearchHit>>().Task);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var shard = Returns("s1");
        Assert.Throws<ArgumentNullException>(() => new SearchService(null!, ShardTimeout, 0));
        Assert.Throws<ArgumentException>(() => new SearchService([], ShardTimeout, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SearchService([shard], TimeSpan.Zero, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SearchService([shard], ShardTimeout, -1));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ValidatesArguments()
    {
        var service = new SearchService([Returns("s1")], ShardTimeout, 0);
        await Assert.ThrowsAsync<ArgumentException>(() => service.SearchAsync("", 10));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SearchAsync("  ", 10));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SearchAsync("q", 0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AsksEveryShardForFullTopK()
    {
        var s1 = Returns("s1");
        var s2 = Returns("s2");

        await new SearchService([s1, s2], ShardTimeout, 0).SearchAsync("cats", 7);

        Assert.Equal([("cats", 7)], s1.Calls);
        Assert.Equal([("cats", 7)], s2.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MergesTopK_ByScoreThenId()
    {
        var s1 = Returns("s1", ("a", 0.9), ("b", 0.5), ("c", 0.1));
        var s2 = Returns("s2", ("d", 0.95), ("e", 0.5), ("f", 0.4));

        var response = await new SearchService([s1, s2], ShardTimeout, 0).SearchAsync("q", 4);

        Assert.Equal(
            [new SearchHit("d", 0.95), new SearchHit("a", 0.9), new SearchHit("b", 0.5), new SearchHit("e", 0.5)],
            response.Hits);
        Assert.Empty(response.FailedShards);
        Assert.False(response.IsPartial);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task TieBreak_IsOrdinal()
    {
        var s1 = Returns("s1", ("b", 1), ("B", 1), ("a", 1));
        var response = await new SearchService([s1], ShardTimeout, 0).SearchAsync("q", 3);
        Assert.Equal(["B", "a", "b"], response.Hits.Select(h => h.DocumentId));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllBestResultsFromOneShard()
    {
        var s1 = Returns("s1", ("a", 0.99), ("b", 0.98), ("c", 0.97));
        var s2 = Returns("s2", ("x", 0.1));

        var response = await new SearchService([s1, s2], ShardTimeout, 0).SearchAsync("q", 3);
        Assert.Equal(["a", "b", "c"], response.Hits.Select(h => h.DocumentId));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DuplicateDocuments_KeptOnce_WithMaxScore()
    {
        var s1 = Returns("s1", ("a", 0.5), ("b", 0.4));
        var s2 = Returns("s2", ("a", 0.8), ("c", 0.3));

        var response = await new SearchService([s1, s2], ShardTimeout, 0).SearchAsync("q", 10);

        Assert.Equal([new SearchHit("a", 0.8), new SearchHit("b", 0.4), new SearchHit("c", 0.3)], response.Hits);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedShard_WithinLimit_PartialResult()
    {
        var response = await new SearchService([Returns("s1", ("a", 1)), Fails("s2")], ShardTimeout, 1).SearchAsync("q", 10);

        Assert.Equal([new SearchHit("a", 1)], response.Hits);
        Assert.Equal(["s2"], response.FailedShards);
        Assert.True(response.IsPartial);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SynchronousThrow_IsAFailedShard()
    {
        var sync = new FakeShard("s2", (_, _, _) => throw new InvalidOperationException("sync"));
        var response = await new SearchService([Returns("s1", ("a", 1)), sync], ShardTimeout, 1).SearchAsync("q", 10);
        Assert.Equal(["s2"], response.FailedShards);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task TooManyFailures_Throws()
    {
        var service = new SearchService([Fails("s1"), Returns("s2", ("a", 1)), Fails("s3")], ShardTimeout, 1);

        var ex = await Assert.ThrowsAsync<SearchUnavailableException>(() => service.SearchAsync("q", 10));
        Assert.Equal(["s1", "s3"], ex.FailedShards);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ZeroAllowedFailures_AnyFailureThrows()
    {
        var service = new SearchService([Returns("s1", ("a", 1)), Fails("s2")], ShardTimeout, 0);
        await Assert.ThrowsAsync<SearchUnavailableException>(() => service.SearchAsync("q", 10));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task HangingShard_IgnoringToken_TimesOut()
    {
        var sw = Stopwatch.StartNew();
        var response = await new SearchService([Hangs("s1"), Returns("s2", ("a", 1))], ShardTimeout, 1).SearchAsync("q", 10);
        sw.Stop();

        Assert.Equal(["s1"], response.FailedShards);
        Assert.Equal([new SearchHit("a", 1)], response.Hits);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(3), $"took {sw.Elapsed}");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ShardToken_IsCancelledOnTimeout()
    {
        var slow = new FakeShard("s1", async (_, _, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return [];
        });

        var response = await new SearchService([slow], ShardTimeout, 1).SearchAsync("q", 10);

        Assert.Equal(["s1"], response.FailedShards);
        Assert.True(slow.LastToken.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ShardsAreQueriedInParallel()
    {
        var started = 0;
        var all = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeShard Waiting(string name) => new(name, async (_, _, _) =>
        {
            if (Interlocked.Increment(ref started) == 3) all.SetResult();
            await all.Task;
            return [new SearchHit(name, 1)];
        });

        var response = await new SearchService([Waiting("a"), Waiting("b"), Waiting("c")], Long, 0).SearchAsync("q", 10);
        Assert.Equal(3, response.Hits.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedShards_KeepShardOrder()
    {
        var slowFail = new FakeShard("s1", async (_, _, _) =>
        {
            await Task.Delay(50);
            throw new IOException();
        });

        var response = await new SearchService([slowFail, Returns("s2"), Fails("s3")], ShardTimeout, 2).SearchAsync("q", 10);
        Assert.Equal(["s1", "s3"], response.FailedShards);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancellation_Throws_NotCountedAsFailure()
    {
        using var cts = new CancellationTokenSource();
        var task = new SearchService([Hangs("s1"), Hangs("s2")], Long, 2).SearchAsync("q", 10, cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }
}
