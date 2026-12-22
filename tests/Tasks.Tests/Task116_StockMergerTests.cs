using System.Runtime.CompilerServices;
using Tasks.InterviewTasks.Task116_StockMerge;

namespace Tasks.Tests;

public class Task116_StockMergerTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Source(IEnumerable<StockItem> items, bool infinite = false) : IAsyncEnumerable<StockItem>
    {
        public int Read;
        public bool Disposed;
        public CancellationToken Token;

        public IAsyncEnumerator<StockItem> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        {
            Token = cancellationToken;
            return Iterate(cancellationToken);
        }

        private async IAsyncEnumerator<StockItem> Iterate(CancellationToken cancellationToken)
        {
            try
            {
                if (infinite)
                {
                    for (var i = 0; ; i++)
                    {
                        await Task.Yield();
                        cancellationToken.ThrowIfCancellationRequested();
                        Read++;
                        yield return new StockItem($"sku{i:D9}", 1);
                    }
                }

                foreach (var item in items)
                {
                    await Task.Yield();
                    cancellationToken.ThrowIfCancellationRequested();
                    Read++;
                    yield return item;
                }
            }
            finally
            {
                Disposed = true;
            }
        }
    }

    private static Source Of(params (string Sku, int Qty)[] items) =>
        new(items.Select(i => new StockItem(i.Sku, i.Qty)).ToArray());

    private static async Task<List<StockItem>> ToList(IAsyncEnumerable<StockItem> source)
    {
        var result = new List<StockItem>();
        await foreach (var item in source)
            result.Add(item);
        return result;
    }

    [Fact]
    public void NullSources_ThrowImmediately()
    {
        Assert.Throws<ArgumentNullException>(() => StockMerger.Merge(null!, Of()));
        Assert.Throws<ArgumentNullException>(() => StockMerger.Merge(Of(), null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task BothEmpty_Empty()
    {
        Assert.Empty(await ToList(StockMerger.Merge(Of(), Of())));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OneEmpty_ReturnsOther()
    {
        var result = await ToList(StockMerger.Merge(Of(), Of(("a", 1), ("b", 2))));
        Assert.Equal([new StockItem("a", 1), new StockItem("b", 2)], result);

        result = await ToList(StockMerger.Merge(Of(("a", 1)), Of()));
        Assert.Equal([new StockItem("a", 1)], result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Interleaves_AndSumsCommonSkus()
    {
        var first = Of(("a", 1), ("c", 3), ("d", 4), ("f", 6));
        var second = Of(("b", 20), ("c", 30), ("f", 60), ("g", 70));

        var result = await ToList(StockMerger.Merge(first, second));

        Assert.Equal(
            [
                new StockItem("a", 1), new StockItem("b", 20), new StockItem("c", 33),
                new StockItem("d", 4), new StockItem("f", 66), new StockItem("g", 70),
            ],
            result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UsesOrdinalComparison()
    {
        // Ordinal: заглавные буквы раньше строчных. Культурное сравнение дало бы другой порядок.
        var first = Of(("B", 1), ("a", 1));
        var second = Of(("C", 1), ("b", 1));

        var result = await ToList(StockMerger.Merge(first, second));

        Assert.Equal(["B", "C", "a", "b"], result.Select(i => i.Sku));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task IsStreaming_WorksWithInfiniteSources()
    {
        var first = new Source([], infinite: true);
        var second = new Source([], infinite: true);
        var taken = new List<StockItem>();

        await foreach (var item in StockMerger.Merge(first, second))
        {
            taken.Add(item);
            if (taken.Count == 3) break;
        }

        Assert.Equal([new StockItem("sku000000000", 2), new StockItem("sku000000001", 2), new StockItem("sku000000002", 2)], taken);
        Assert.InRange(first.Read, 3, 5);
        Assert.InRange(second.Read, 3, 5);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Break_DisposesBothSources()
    {
        var first = Of(("a", 1), ("b", 1), ("c", 1));
        var second = Of(("a", 1), ("x", 1));

        await foreach (var _ in StockMerger.Merge(first, second))
            break;

        Assert.True(first.Disposed);
        Assert.True(second.Disposed);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FullEnumeration_DisposesBothSources()
    {
        var first = Of(("a", 1));
        var second = Of(("b", 1));

        await ToList(StockMerger.Merge(first, second));

        Assert.True(first.Disposed);
        Assert.True(second.Disposed);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UnsortedSource_Throws_AndDisposesBoth(bool firstIsBad)
    {
        var bad = Of(("a", 1), ("c", 1), ("b", 1));
        var good = Of(("a", 1), ("z", 1));
        var (first, second) = firstIsBad ? (bad, good) : (good, bad);

        await Assert.ThrowsAsync<InvalidOperationException>(() => ToList(StockMerger.Merge(first, second)));
        Assert.True(first.Disposed);
        Assert.True(second.Disposed);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DuplicateInsideOneSource_Throws()
    {
        var first = Of(("a", 1), ("a", 2));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ToList(StockMerger.Merge(first, Of())));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UnsortedTail_IsDetectedToo()
    {
        var first = Of(("a", 1));
        var second = Of(("b", 1), ("c", 1), ("c", 1));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ToList(StockMerger.Merge(first, second)));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Error_IsRaisedWhenDetected_NotUpFront()
    {
        var first = Of(("a", 1), ("b", 1), ("c", 1), ("a", 1));
        var received = new List<string>();

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await foreach (var item in StockMerger.Merge(first, Of()))
                received.Add(item.Sku);
        });

        Assert.Equal(["a", "b"], received.Take(2));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Token_IsPassedToBothSources()
    {
        using var cts = new CancellationTokenSource();
        var first = Of(("a", 1));
        var second = Of(("b", 1));

        await foreach (var _ in StockMerger.Merge(first, second).WithCancellation(cts.Token)) { }

        Assert.True(first.Token.CanBeCanceled);
        Assert.True(second.Token.CanBeCanceled);
        cts.Cancel();
        Assert.True(first.Token.IsCancellationRequested);
        Assert.True(second.Token.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ParameterToken_IsPassedToo()
    {
        using var cts = new CancellationTokenSource();
        var first = Of(("a", 1));

        await ToList(StockMerger.Merge(first, Of(), cts.Token));

        cts.Cancel();
        Assert.True(first.Token.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_StopsInfiniteMerge()
    {
        using var cts = new CancellationTokenSource();
        var first = new Source([], infinite: true);
        var second = new Source([], infinite: true);
        var count = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in StockMerger.Merge(first, second).WithCancellation(cts.Token))
            {
                if (++count == 10) cts.Cancel();
            }
        });

        Assert.True(first.Disposed);
        Assert.True(second.Disposed);
    }
}
