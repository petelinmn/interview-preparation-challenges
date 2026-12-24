using Tasks.InterviewTasks.Task141_ProductSync;

namespace Tasks.Tests;

public class Task141_ProductSyncTests
{
    private sealed class FakeFeed : IProductFeed
    {
        public Dictionary<string, FeedPage> Pages = new();
        public List<string?> Requested = [];
        public CancellationToken LastToken;
        public Exception? Error;
        public string? ErrorCursor;

        public Task<FeedPage> GetPageAsync(string? cursor, CancellationToken ct)
        {
            Requested.Add(cursor);
            LastToken = ct;
            if (Error is not null && ErrorCursor == cursor) throw Error;
            return Task.FromResult(Pages[cursor ?? ""]);
        }
    }

    private sealed class FakeStore : IProductStore
    {
        public Dictionary<string, ProductRecord> Data = new();
        public List<string[]> GetCalls = [];
        public List<ProductRecord[]> UpsertCalls = [];
        public CancellationToken LastToken;

        public Task<IReadOnlyDictionary<string, ProductRecord>> GetManyAsync(
            IReadOnlyCollection<string> skus, CancellationToken ct)
        {
            LastToken = ct;
            GetCalls.Add(skus.ToArray());
            IReadOnlyDictionary<string, ProductRecord> result = skus
                .Where(Data.ContainsKey)
                .ToDictionary(s => s, s => Data[s]);
            return Task.FromResult(result);
        }

        public Task UpsertManyAsync(IReadOnlyCollection<ProductRecord> products, CancellationToken ct)
        {
            UpsertCalls.Add(products.ToArray());
            foreach (var p in products) Data[p.Sku] = p;
            return Task.CompletedTask;
        }
    }

    private readonly FakeFeed _feed = new();
    private readonly FakeStore _store = new();

    private ProductSync Create(int batch = 100) => new(_feed, _store, batch);

    private static FeedProduct P(string sku, string name = "Name", decimal price = 10m) => new(sku, name, price);

    private static FeedPage Page(string? next, params FeedProduct[] items) => new(items, next);

    [Fact]
    public void Constructor_ValidatesBatchSize() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProductSync(_feed, _store, 0));

    [Fact(Timeout = 10_000)]
    public async Task WalksAllPages_ByCursor()
    {
        _feed.Pages[""] = Page("c1", P("a"));
        _feed.Pages["c1"] = Page("c2", P("b"));
        _feed.Pages["c2"] = Page(null, P("c"));

        var report = await Create().SyncAsync();

        Assert.Equal([null, "c1", "c2"], _feed.Requested);
        Assert.Equal(new SyncReport(3, 3, 0, 0, 0), report);
        Assert.Equal(3, _store.Data.Count);
    }

    [Fact(Timeout = 10_000)]
    public async Task EmptyFeed_OnePage_NoStoreCalls()
    {
        _feed.Pages[""] = Page(null);

        var report = await Create().SyncAsync();

        Assert.Equal(new SyncReport(1, 0, 0, 0, 0), report);
        Assert.Empty(_store.GetCalls);
        Assert.Empty(_store.UpsertCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task ClassifiesAddedUpdatedUnchanged_AndWritesOnlyChanges()
    {
        _store.Data["same"] = new ProductRecord("same", "Same", 5m);
        _store.Data["price"] = new ProductRecord("price", "Item", 5m);
        _store.Data["name"] = new ProductRecord("name", "Old", 5m);
        _feed.Pages[""] = Page(null,
            P("same", "Same", 5m), P("price", "Item", 6m), P("name", "New", 5m), P("fresh", "Fresh", 1m));

        var report = await Create().SyncAsync();

        Assert.Equal(new SyncReport(1, 1, 2, 1, 0), report);
        var written = Assert.Single(_store.UpsertCalls);
        Assert.Equal(["fresh", "name", "price"], written.Select(p => p.Sku).OrderBy(s => s));
        Assert.Equal(6m, _store.Data["price"].Price);
    }

    [Fact(Timeout = 10_000)]
    public async Task OneLookupPerPage_WithAllSkus()
    {
        _feed.Pages[""] = Page("c1", P("a"), P("b"), P("c"));
        _feed.Pages["c1"] = Page(null, P("d"), P("e"));

        await Create().SyncAsync();

        Assert.Equal(2, _store.GetCalls.Count);
        Assert.Equal(["a", "b", "c"], _store.GetCalls[0].OrderBy(x => x));
        Assert.Equal(["d", "e"], _store.GetCalls[1].OrderBy(x => x));
    }

    [Fact(Timeout = 10_000)]
    public async Task InvalidItems_AreSkipped()
    {
        _feed.Pages[""] = Page(null,
            P(""), P("  "), P("ok1"), P("x", " "), P("neg", "Neg", -1m), P("free", "Free", 0m));

        var report = await Create().SyncAsync();

        Assert.Equal(new SyncReport(1, 2, 0, 0, 4), report);
        Assert.Equal(["free", "ok1"], _store.Data.Keys.OrderBy(k => k));
    }

    [Fact(Timeout = 10_000)]
    public async Task DuplicateSkuInPage_LastWins_EarlierCountedAsSkipped()
    {
        _feed.Pages[""] = Page(null, P("a", "First", 1m), P("b"), P("a", "Second", 2m), P("a", "Third", 3m));

        var report = await Create().SyncAsync();

        Assert.Equal(new SyncReport(1, 2, 0, 0, 2), report);
        Assert.Equal(new ProductRecord("a", "Third", 3m), _store.Data["a"]);
    }

    [Fact(Timeout = 10_000)]
    public async Task Upserts_AreChunkedByBatchSize()
    {
        _feed.Pages[""] = Page(null, Enumerable.Range(1, 7).Select(i => P($"s{i}")).ToArray());

        await Create(batch: 3).SyncAsync();

        Assert.Equal([3, 3, 1], _store.UpsertCalls.Select(c => c.Length));
    }

    [Fact(Timeout = 10_000)]
    public async Task LoopingCursor_Throws()
    {
        _feed.Pages[""] = Page("c1", P("a"));
        _feed.Pages["c1"] = Page("c2", P("b"));
        _feed.Pages["c2"] = Page("c1", P("c"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().SyncAsync());

        Assert.Equal(3, _feed.Requested.Count);
    }

    [Fact(Timeout = 10_000)]
    public async Task SelfReferencingCursor_Throws()
    {
        _feed.Pages[""] = Page("c1", P("a"));
        _feed.Pages["c1"] = Page("c1", P("b"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().SyncAsync());
    }

    [Fact(Timeout = 10_000)]
    public async Task FeedFailure_Propagates_PreviousPagesStay_AndRerunIsIdempotent()
    {
        _feed.Pages[""] = Page("c1", P("a"));
        _feed.Pages["c1"] = Page(null, P("b"));
        _feed.ErrorCursor = "c1";
        _feed.Error = new HttpRequestException("feed down");

        await Assert.ThrowsAsync<HttpRequestException>(() => Create().SyncAsync());
        Assert.Equal(["a"], _store.Data.Keys);

        _feed.Error = null;
        var report = await Create().SyncAsync();

        Assert.Equal(new SyncReport(2, 1, 0, 1, 0), report);
    }

    [Fact(Timeout = 10_000)]
    public async Task TokenIsPassedToFeedAndStore()
    {
        _feed.Pages[""] = Page(null, P("a"));
        using var cts = new CancellationTokenSource();

        await Create().SyncAsync(cts.Token);

        Assert.Equal(cts.Token, _feed.LastToken);
        Assert.Equal(cts.Token, _store.LastToken);
    }
}
