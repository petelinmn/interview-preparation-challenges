using Tasks.Task78_ParallelForEach;

namespace Tasks.Tests;

public class Task78_ParallelLoopsTests
{
    [Fact(Timeout = 10000)]
    public async Task FetchAll_ReturnsResultPerId()
    {
        var result = await ParallelLoops.FetchAllAsync([1, 2, 3], (id, _) => ValueTask.FromResult($"v{id}"), 2);

        Assert.Equal(new Dictionary<int, string> { [1] = "v1", [2] = "v2", [3] = "v3" }, result);
    }

    [Fact(Timeout = 10000)]
    public async Task FetchAll_RespectsMaxDegree()
    {
        var current = 0;
        var peak = 0;

        await ParallelLoops.FetchAllAsync(Enumerable.Range(0, 20), async (id, _) =>
        {
            var now = Interlocked.Increment(ref current);
            int seen;
            while (now > (seen = Volatile.Read(ref peak)) && Interlocked.CompareExchange(ref peak, now, seen) != seen) { }

            await Task.Delay(30);
            Interlocked.Decrement(ref current);
            return id.ToString();
        }, 3);

        Assert.InRange(peak, 2, 3);
    }

    [Fact(Timeout = 10000)]
    public async Task FetchAll_Failure_PropagatesAndCancelsOthers()
    {
        var cancelledSeen = 0;

        var ex = await Record.ExceptionAsync(() => ParallelLoops.FetchAllAsync(Enumerable.Range(0, 4), async (id, ct) =>
        {
            if (id == 0) throw new InvalidOperationException("boom");
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
            catch (OperationCanceledException)
            {
                Interlocked.Increment(ref cancelledSeen);
                throw;
            }

            return "x";
        }, 4));

        Assert.IsType<InvalidOperationException>(ex);
        Assert.True(cancelledSeen >= 1, "остальные вызовы должны получить отмену");
    }

    [Fact(Timeout = 10000)]
    public async Task FetchAll_ExternalCancellation_Throws()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ParallelLoops.FetchAllAsync([1, 2], async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return "x";
        }, 2, cts.Token));
    }

    [Fact]
    public async Task FetchAll_InvalidDegree_Throws() =>
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => ParallelLoops.FetchAllAsync([1], (_, _) => ValueTask.FromResult("x"), 0));

    [Fact]
    public void SquaresInOrder_KeepsOrder()
    {
        var numbers = Enumerable.Range(1, 5000).ToList();

        var squares = ParallelLoops.SquaresInOrder(numbers);

        Assert.Equal(numbers.Select(n => n * n), squares);
    }

    [Theory]
    [InlineData(0, 10, 4)]
    [InlineData(2, 3, 1)]
    [InlineData(0, 2, 0)]
    [InlineData(10, 10, 0)]
    [InlineData(20, 10, 0)]
    [InlineData(0, 100, 25)]
    [InlineData(0, 100000, 9592)]
    public void CountPrimes(int from, int to, int expected) =>
        Assert.Equal(expected, ParallelLoops.CountPrimes(from, to));
}
