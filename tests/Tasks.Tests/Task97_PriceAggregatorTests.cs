using System.Diagnostics;
using Tasks.InterviewTasks.Task97_BestPrice;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task97_PriceAggregatorTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;
    private static readonly TimeSpan ProviderTimeout = TimeSpan.FromMilliseconds(200);

    private sealed class FakeProvider(string name, Func<CancellationToken, Task<decimal?>> handler) : IPriceProvider
    {
        public int Calls;
        public CancellationToken LastToken;
        public string? LastSku;

        public string Name => name;

        public Task<decimal?> GetPrice(string sku, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            LastSku = sku;
            LastToken = cancellationToken;
            return handler(cancellationToken);
        }
    }

    private static FakeProvider Fixed(string name, decimal? price) =>
        new(name, _ => Task.FromResult(price));

    /// <summary>Поставщик, который никогда не отвечает и не смотрит на токен.</summary>
    private static FakeProvider Hanging(string name) =>
        new(name, _ => new TaskCompletionSource<decimal?>().Task);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new PriceAggregator(null!, ProviderTimeout));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PriceAggregator([], TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PriceAggregator([], TimeSpan.FromSeconds(-1)));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptySku_Throws()
    {
        var aggregator = new PriceAggregator([Fixed("a", 1)], ProviderTimeout);

        await Assert.ThrowsAnyAsync<ArgumentException>(() => aggregator.GetBestPriceAsync(""));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => aggregator.GetBestPriceAsync(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReturnsMinimalPrice()
    {
        var a = Fixed("a", 30);
        var b = Fixed("b", 10);
        var c = Fixed("c", 20);

        var best = await new PriceAggregator([a, b, c], ProviderTimeout).GetBestPriceAsync("sku-1");

        Assert.Equal(new BestPrice("b", 10), best);
        Assert.Equal("sku-1", a.LastSku);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Tie_FirstInListWins()
    {
        var best = await new PriceAggregator([Fixed("a", 50), Fixed("b", 10), Fixed("c", 10)], ProviderTimeout)
            .GetBestPriceAsync("sku");

        Assert.Equal(new BestPrice("b", 10), best);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NoProviders_ReturnsNull()
    {
        Assert.Null(await new PriceAggregator([], ProviderTimeout).GetBestPriceAsync("sku"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task BadAnswers_AreIgnored()
    {
        var providers = new IPriceProvider[]
        {
            Fixed("null", null),
            Fixed("zero", 0),
            Fixed("negative", -5),
            new FakeProvider("async", _ => Task.FromException<decimal?>(new HttpRequestException())),
            new FakeProvider("sync", _ => throw new InvalidOperationException()),
            Fixed("ok", 42),
        };

        var best = await new PriceAggregator(providers, ProviderTimeout).GetBestPriceAsync("sku");

        Assert.Equal(new BestPrice("ok", 42), best);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NobodyAnswers_ReturnsNull()
    {
        var providers = new IPriceProvider[]
        {
            Fixed("null", null),
            new FakeProvider("fail", _ => Task.FromException<decimal?>(new HttpRequestException())),
            Hanging("slow"),
        };

        Assert.Null(await new PriceAggregator(providers, ProviderTimeout).GetBestPriceAsync("sku"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ProvidersAreAskedInParallel()
    {
        var gates = Enumerable.Range(0, 3)
            .Select(_ => new TaskCompletionSource<decimal?>(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();
        var providers = gates.Select((g, i) => new FakeProvider($"p{i}", _ => g.Task)).ToArray();

        var run = new PriceAggregator(providers, TimeSpan.FromSeconds(30)).GetBestPriceAsync("sku");

        await TestWait.Until(() => providers.All(p => Volatile.Read(ref p.Calls) == 1),
            "providers should be asked at the same time");

        gates[2].SetResult(5);
        gates[0].SetResult(7);
        gates[1].SetResult(3);

        Assert.Equal(new BestPrice("p1", 3), await run.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task HangingProvider_DoesNotBlock_AndOthersStillCount()
    {
        var slow = Hanging("slow");
        var sw = Stopwatch.StartNew();

        var best = await new PriceAggregator([slow, Fixed("fast", 15)], ProviderTimeout)
            .GetBestPriceAsync("sku")
            .WaitAsync(Short);

        Assert.Equal(new BestPrice("fast", 15), best);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(3), $"took {sw.Elapsed}");
        Assert.True(slow.LastToken.IsCancellationRequested, "provider token should be canceled after its timeout");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task LateAnswer_IsIgnored_EvenIfCheaper()
    {
        var late = new FakeProvider("late", async ct =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2), CancellationToken.None); // не слушает токен
            return 1m;
        });

        var best = await new PriceAggregator([late, Fixed("fast", 100)], ProviderTimeout)
            .GetBestPriceAsync("sku")
            .WaitAsync(Short);

        Assert.Equal(new BestPrice("fast", 100), best);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExternalToken_ReachesProvider()
    {
        using var cts = new CancellationTokenSource();
        var p = Fixed("a", 1);

        await new PriceAggregator([p], TimeSpan.FromSeconds(30)).GetBestPriceAsync("sku", cts.Token);
        Assert.False(p.LastToken.IsCancellationRequested);

        var hanging = new FakeProvider("h", ct => Task.Delay(Timeout.Infinite, ct).ContinueWith(_ => (decimal?)null));
        var run = new PriceAggregator([hanging], TimeSpan.FromSeconds(30)).GetBestPriceAsync("sku", cts.Token);
        await TestWait.Until(() => Volatile.Read(ref hanging.Calls) == 1);

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Short));
        Assert.True(hanging.LastToken.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_ThrowsInsteadOfNull_EvenWhenProviderIgnoresToken()
    {
        using var cts = new CancellationTokenSource();
        var slow = Hanging("slow");
        var run = new PriceAggregator([slow, Fixed("fast", 1)], TimeSpan.FromSeconds(30))
            .GetBestPriceAsync("sku", cts.Token);

        await TestWait.Until(() => Volatile.Read(ref slow.Calls) == 1);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceled_ProvidersNotCalled()
    {
        var p = Fixed("a", 1);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new PriceAggregator([p], ProviderTimeout).GetBestPriceAsync("sku", new CancellationToken(canceled: true)));

        Assert.Equal(0, p.Calls);
    }
}
