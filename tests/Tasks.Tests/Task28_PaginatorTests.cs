using Tasks.Task28_Pagination;

namespace Tasks.Tests;

public class Task28_PaginatorTests
{
    private const int TimeoutMs = 10_000;
    private readonly List<string?> _cursors = [];

    private Task<Page<int>> GetPage(string? cursor, CancellationToken _)
    {
        _cursors.Add(cursor);
        return Task.FromResult(cursor switch
        {
            null => new Page<int>([1, 2], "a"),
            "a" => new Page<int>([], "b"),
            _ => new Page<int>([3], null),
        });
    }

    private static async Task<List<int>> Collect(IAsyncEnumerable<int> source)
    {
        var items = new List<int>();
        await foreach (var item in source)
            items.Add(item);
        return items;
    }

    [Fact]
    public void NullGetPage_ThrowsImmediately() =>
        Assert.Throws<ArgumentNullException>(() => { Paginator.ReadAllAsync<int>(null!); });

    [Fact(Timeout = TimeoutMs)]
    public async Task ReadsAllPages_IncludingAfterEmptyOne()
    {
        var items = await Collect(Paginator.ReadAllAsync<int>(GetPage));

        Assert.Equal([1, 2, 3], items);
        Assert.Equal([null, "a", "b"], _cursors);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task PagesAreLoadedLazily()
    {
        var source = Paginator.ReadAllAsync<int>(GetPage);
        Assert.Empty(_cursors);

        await foreach (var item in source)
        {
            Assert.Single(_cursors);
            if (item == 2) break;
        }

        Assert.Single(_cursors);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Token_ReachesGetPage(bool viaWithCancellation)
    {
        using var cts = new CancellationTokenSource();
        CancellationToken seen = default;
        Task<Page<int>> Get(string? cursor, CancellationToken ct)
        {
            seen = ct;
            return Task.FromResult(new Page<int>([1], null));
        }

        if (viaWithCancellation)
            await foreach (var _ in Paginator.ReadAllAsync<int>(Get).WithCancellation(cts.Token)) { }
        else
            await Collect(Paginator.ReadAllAsync<int>(Get, cts.Token));

        Assert.Equal(cts.Token, seen);
    }
}
