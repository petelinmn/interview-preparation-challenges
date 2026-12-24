using Tasks.InterviewTasks.Task134_PriceAlerts;

namespace Tasks.Tests;

public class Task134_PriceAlertCheckerTests
{
    private sealed class FakeAlerts : IAlertStore
    {
        public List<PriceAlert> Active = [];
        public List<long> Marked = [];
        public Exception? MarkError;
        public Exception? GetError;

        public Task<IReadOnlyList<PriceAlert>> GetActiveAsync(CancellationToken ct)
        {
            if (GetError is not null) throw GetError;
            return Task.FromResult<IReadOnlyList<PriceAlert>>(Active.ToList());
        }

        public Task MarkTriggeredAsync(long alertId, CancellationToken ct)
        {
            if (MarkError is not null) throw MarkError;
            Marked.Add(alertId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePrices : IPriceSource
    {
        public Dictionary<string, decimal> Prices = new();
        public List<string[]> Requests = [];
        public Exception? Error;

        public Task<IReadOnlyDictionary<string, decimal>> GetPricesAsync(
            IReadOnlyCollection<string> productIds, CancellationToken ct)
        {
            if (Error is not null) throw Error;
            Requests.Add(productIds.ToArray());
            return Task.FromResult<IReadOnlyDictionary<string, decimal>>(Prices);
        }
    }

    private sealed class FakeNotifier : IPriceNotifier
    {
        public List<(long User, string Product, decimal Price)> Sent = [];
        public HashSet<long> FailForUsers = [];
        public bool CancelOnSend;
        public CancellationTokenSource? Cts;

        public Task NotifyAsync(long userId, string productId, decimal price, CancellationToken ct)
        {
            if (CancelOnSend) { Cts!.Cancel(); throw new OperationCanceledException(Cts.Token); }
            if (FailForUsers.Contains(userId)) throw new InvalidOperationException("smtp");
            Sent.Add((userId, productId, price));
            return Task.CompletedTask;
        }
    }

    private readonly FakeAlerts _alerts = new();
    private readonly FakePrices _prices = new();
    private readonly FakeNotifier _notifier = new();

    private PriceAlertChecker Create() => new(_alerts, _prices, _notifier);

    [Fact(Timeout = 10_000)]
    public async Task NoAlerts_NoPriceCall()
    {
        var count = await Create().CheckAsync();

        Assert.Equal(0, count);
        Assert.Empty(_prices.Requests);
    }

    [Fact(Timeout = 10_000)]
    public async Task OneBatchRequest_WithDistinctProducts()
    {
        _alerts.Active =
        [
            new(1, 10, "p1", 100), new(2, 11, "p1", 90), new(3, 12, "p2", 50),
        ];

        await Create().CheckAsync();

        var request = Assert.Single(_prices.Requests);
        Assert.Equal(["p1", "p2"], request.OrderBy(x => x));
    }

    [Fact(Timeout = 10_000)]
    public async Task Triggers_WhenPriceAtOrBelowTarget()
    {
        _alerts.Active = [new(1, 10, "p1", 100), new(2, 11, "p2", 100), new(3, 12, "p3", 100)];
        _prices.Prices = new() { ["p1"] = 100m, ["p2"] = 100.01m, ["p3"] = 80m };

        var count = await Create().CheckAsync();

        Assert.Equal(2, count);
        Assert.Equal([(10L, "p1", 100m), (12L, "p3", 80m)], _notifier.Sent);
        Assert.Equal([1L, 3L], _alerts.Marked);
    }

    [Fact(Timeout = 10_000)]
    public async Task MissingPrice_Skipped()
    {
        _alerts.Active = [new(1, 10, "p1", 100), new(2, 11, "p2", 100)];
        _prices.Prices = new() { ["p2"] = 50m };

        var count = await Create().CheckAsync();

        Assert.Equal(1, count);
        Assert.Equal([2L], _alerts.Marked);
    }

    [Fact(Timeout = 10_000)]
    public async Task NotifyFailure_DoesNotMark_AndOthersContinue()
    {
        _alerts.Active = [new(1, 10, "p1", 100), new(2, 11, "p1", 100), new(3, 12, "p1", 100)];
        _prices.Prices = new() { ["p1"] = 50m };
        _notifier.FailForUsers = [11];

        var count = await Create().CheckAsync();

        Assert.Equal(2, count);
        Assert.Equal([1L, 3L], _alerts.Marked);
    }

    [Fact(Timeout = 10_000)]
    public async Task Cancellation_Propagates_AndStops()
    {
        _alerts.Active = [new(1, 10, "p1", 100), new(2, 11, "p1", 100)];
        _prices.Prices = new() { ["p1"] = 50m };
        using var cts = new CancellationTokenSource();
        _notifier.CancelOnSend = true;
        _notifier.Cts = cts;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().CheckAsync(cts.Token));

        Assert.Empty(_alerts.Marked);
    }

    [Fact(Timeout = 10_000)]
    public async Task StoreAndPriceErrors_Propagate()
    {
        _alerts.Active = [new(1, 10, "p1", 100)];
        _prices.Prices = new() { ["p1"] = 50m };

        _prices.Error = new InvalidOperationException("prices");
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().CheckAsync());

        _prices.Error = null;
        _alerts.MarkError = new InvalidOperationException("db");
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().CheckAsync());

        _alerts.MarkError = null;
        _alerts.GetError = new InvalidOperationException("db");
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().CheckAsync());
    }
}
