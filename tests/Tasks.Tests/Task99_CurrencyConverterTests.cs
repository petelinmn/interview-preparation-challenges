using System.Collections.Concurrent;
using Tasks.InterviewTasks.Task99_CurrencyConverter;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task99_CurrencyConverterTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

    private readonly ManualTimeProvider _time = new();

    private sealed class FakeProvider(Func<string, string, int, Task<decimal>> handler) : IRateProvider
    {
        private int _calls;
        public ConcurrentQueue<(string From, string To, CancellationToken Token)> Requests { get; } = new();
        public int Calls => Volatile.Read(ref _calls);

        public Task<decimal> GetRate(string from, string to, CancellationToken cancellationToken)
        {
            var n = Interlocked.Increment(ref _calls);
            Requests.Enqueue((from, to, cancellationToken));
            return handler(from, to, n);
        }
    }

    private static FakeProvider Constant(decimal rate) => new((_, _, _) => Task.FromResult(rate));

    private CurrencyConverter Create(IRateProvider provider) => new(provider, Ttl, _time);

    // ---------- аргументы ----------

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new CurrencyConverter(null!, Ttl));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CurrencyConverter(Constant(1), TimeSpan.Zero));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Arguments_AreValidated()
    {
        var converter = Create(Constant(1));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => converter.ConvertAsync(-1, "USD", "EUR"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => converter.ConvertAsync(1, "", "EUR"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => converter.ConvertAsync(1, "USD", null!));
    }

    // ---------- конвертация ----------

    [Fact(Timeout = TimeoutMs)]
    public async Task Converts_AndRoundsAwayFromZero()
    {
        var provider = Constant(2.345m);
        var converter = Create(provider);

        Assert.Equal(2.35m, await converter.ConvertAsync(1, "USD", "EUR"));     // ToEven дал бы 2.34
        Assert.Equal(23.45m, await converter.ConvertAsync(10, "USD", "EUR"));
        Assert.Equal(0m, await converter.ConvertAsync(0, "USD", "EUR"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SameCurrency_ReturnsAmount_WithoutProvider()
    {
        var provider = Constant(3);
        var converter = Create(provider);

        Assert.Equal(12.35m, await converter.ConvertAsync(12.345m, "usd", "USD"));
        Assert.Equal(0, provider.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CurrencyCodes_AreCaseInsensitive_AndUpperCasedForProvider()
    {
        var provider = Constant(2);
        var converter = Create(provider);

        await converter.ConvertAsync(1, "usd", "eur");
        await converter.ConvertAsync(1, "USD", "Eur");

        Assert.Equal(1, provider.Calls);
        Assert.True(provider.Requests.TryPeek(out var r));
        Assert.Equal(("USD", "EUR"), (r.From, r.To));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReversePair_IsSeparateEntry()
    {
        var provider = new FakeProvider((from, _, _) => Task.FromResult(from == "USD" ? 0.9m : 1.1m));
        var converter = Create(provider);

        Assert.Equal(90m, await converter.ConvertAsync(100, "USD", "EUR"));
        Assert.Equal(110m, await converter.ConvertAsync(100, "EUR", "USD"));
        Assert.Equal(2, provider.Calls);
    }

    // ---------- TTL ----------

    [Fact(Timeout = TimeoutMs)]
    public async Task Rate_IsCachedForTtl_ThenReloaded()
    {
        var provider = new FakeProvider((_, _, n) => Task.FromResult((decimal)n));
        var converter = Create(provider);

        Assert.Equal(1m, await converter.ConvertAsync(1, "USD", "EUR"));

        _time.Advance(Ttl - TimeSpan.FromSeconds(1));
        Assert.Equal(1m, await converter.ConvertAsync(1, "USD", "EUR"));
        Assert.Equal(1, provider.Calls);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(2m, await converter.ConvertAsync(1, "USD", "EUR"));
        Assert.Equal(2, provider.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Ttl_CountsFromMomentRateWasReceived()
    {
        var gate = new TaskCompletionSource<decimal>(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new FakeProvider((_, _, n) => n == 1 ? gate.Task : Task.FromResult(99m));
        var converter = Create(provider);

        var first = converter.ConvertAsync(1, "USD", "EUR");
        await TestWait.Until(() => provider.Calls == 1);

        _time.Advance(Ttl + TimeSpan.FromMinutes(1)); // провайдер думал дольше ttl
        var waiter = converter.ConvertAsync(1, "USD", "EUR");
        Assert.Equal(1, provider.Calls); // загрузка в процессе не считается устаревшей

        gate.SetResult(2m);
        Assert.Equal(2m, await first.WaitAsync(Short));
        Assert.Equal(2m, await waiter.WaitAsync(Short));

        _time.Advance(Ttl - TimeSpan.FromSeconds(1));
        Assert.Equal(2m, await converter.ConvertAsync(1, "USD", "EUR"));
        Assert.Equal(1, provider.Calls);
    }

    // ---------- stampede ----------

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentCalls_ShareOneLoad()
    {
        var gate = new TaskCompletionSource<decimal>(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new FakeProvider((_, _, _) => gate.Task);
        var converter = Create(provider);

        var calls = Enumerable.Range(0, 200)
            .Select(i => Task.Run(() => converter.ConvertAsync(i, "USD", "EUR")))
            .ToArray();

        await TestWait.Until(() => provider.Calls >= 1);
        await Task.Delay(50);
        gate.SetResult(2m);

        var results = await Task.WhenAll(calls).WaitAsync(Short);

        Assert.Equal(1, provider.Calls);
        Assert.Equal(Enumerable.Range(0, 200).Select(i => i * 2m), results);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DifferentPairs_LoadIndependently()
    {
        var usdGate = new TaskCompletionSource<decimal>(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new FakeProvider((from, _, _) => from == "USD" ? usdGate.Task : Task.FromResult(3m));
        var converter = Create(provider);

        var slow = converter.ConvertAsync(1, "USD", "EUR");
        Assert.Equal(3m, await converter.ConvertAsync(1, "GBP", "EUR").WaitAsync(Short));
        Assert.False(slow.IsCompleted);

        usdGate.SetResult(1m);
        await slow.WaitAsync(Short);
    }

    // ---------- ошибки ----------

    [Fact(Timeout = TimeoutMs)]
    public async Task Failure_GoesToAllWaiters_AndIsNotCached()
    {
        var gate = new TaskCompletionSource<decimal>(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new FakeProvider((_, _, n) => n == 1 ? gate.Task : Task.FromResult(5m));
        var converter = Create(provider);

        var a = converter.ConvertAsync(1, "USD", "EUR");
        var b = converter.ConvertAsync(1, "USD", "EUR");
        await TestWait.Until(() => provider.Calls == 1);

        gate.SetException(new HttpRequestException("api down"));

        await Assert.ThrowsAsync<HttpRequestException>(() => a.WaitAsync(Short));
        await Assert.ThrowsAsync<HttpRequestException>(() => b.WaitAsync(Short));

        Assert.Equal(5m, await converter.ConvertAsync(1, "USD", "EUR"));
        Assert.Equal(2, provider.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SyncThrowingProvider_IsHandledLikeFailure()
    {
        var provider = new FakeProvider((_, _, n) => n == 1 ? throw new InvalidOperationException("boom") : Task.FromResult(5m));
        var converter = Create(provider);

        await Assert.ThrowsAsync<InvalidOperationException>(() => converter.ConvertAsync(1, "USD", "EUR"));
        Assert.Equal(5m, await converter.ConvertAsync(1, "USD", "EUR"));
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task NonPositiveRate_IsFailure_AndNotCached(int badRate)
    {
        var provider = new FakeProvider((_, _, n) => Task.FromResult(n == 1 ? badRate : 4m));
        var converter = Create(provider);

        await Assert.ThrowsAsync<InvalidOperationException>(() => converter.ConvertAsync(1, "USD", "EUR"));
        Assert.Equal(4m, await converter.ConvertAsync(1, "USD", "EUR"));
    }

    // ---------- отмена ----------

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceled_ProviderNotCalled()
    {
        var provider = Constant(1);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Create(provider).ConvertAsync(1, "USD", "EUR", new CancellationToken(canceled: true)));

        Assert.Equal(0, provider.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancelingOneCaller_DoesNotAffectOthers()
    {
        var gate = new TaskCompletionSource<decimal>(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new FakeProvider((_, _, _) => gate.Task);
        var converter = Create(provider);
        using var cts = new CancellationTokenSource();

        var first = converter.ConvertAsync(1, "USD", "EUR", cts.Token); // он запустил загрузку
        var second = converter.ConvertAsync(1, "USD", "EUR");
        await TestWait.Until(() => provider.Calls == 1);

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first.WaitAsync(Short));
        Assert.False(second.IsCompleted);

        gate.SetResult(7m);
        Assert.Equal(7m, await second.WaitAsync(Short));
        Assert.Equal(1, provider.Calls);

        Assert.True(provider.Requests.TryPeek(out var r));
        Assert.False(r.Token.CanBeCanceled, "the shared load must not use a caller's token");
    }
}
