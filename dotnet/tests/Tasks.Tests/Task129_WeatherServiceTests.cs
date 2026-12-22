using System.Diagnostics;
using Tasks.InterviewTasks.Task129_WeatherFallback;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task129_WeatherServiceTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan ProviderTimeout = TimeSpan.FromMilliseconds(200);

    private sealed class FakeProvider : IWeatherProvider
    {
        public Func<string, CancellationToken, Task<double>> Handler = (_, _) => Task.FromResult(20.0);
        public readonly List<string> Cities = new();
        public CancellationToken LastToken;

        public Task<double> GetTemperature(string city, CancellationToken cancellationToken)
        {
            lock (Cities) Cities.Add(city);
            LastToken = cancellationToken;
            return Handler(city, cancellationToken);
        }

        public void Fail() => Handler = (_, _) => Task.FromException<double>(new HttpRequestException("down"));
        public void Hang() => Handler = (_, _) => new TaskCompletionSource<double>().Task;
        public void Return(double t) => Handler = (_, _) => Task.FromResult(t);
    }

    private static (WeatherService Service, FakeProvider Provider, ManualTimeProvider Time) Create(TimeSpan? timeout = null)
    {
        var provider = new FakeProvider();
        var time = new ManualTimeProvider();
        return (new WeatherService(provider, time, timeout ?? ProviderTimeout), provider, time);
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new WeatherService(null!, new ManualTimeProvider(), ProviderTimeout));
        Assert.Throws<ArgumentNullException>(() => new WeatherService(new FakeProvider(), null!, ProviderTimeout));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WeatherService(new FakeProvider(), new ManualTimeProvider(), TimeSpan.Zero));
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task EmptyCity_Throws(string? city)
    {
        var (service, _, _) = Create();
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetAsync(city!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Fresh_ReturnedNotStale_CityNormalized()
    {
        var (service, provider, time) = Create();
        provider.Return(-3.5);

        var result = await service.GetAsync("  Moscow ");

        Assert.Equal(new WeatherResult(-3.5, time.GetUtcNow(), false), result);
        Assert.Equal(["moscow"], provider.Cities);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlwaysCallsProvider_WhenItWorks()
    {
        var (service, provider, _) = Create();

        await service.GetAsync("moscow");
        provider.Return(25);
        var result = await service.GetAsync("moscow");

        Assert.Equal(25, result.Temperature);
        Assert.Equal(2, provider.Cities.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Failure_ReturnsLastKnown_AsStale()
    {
        var (service, provider, time) = Create();
        var observedAt = time.GetUtcNow();
        await service.GetAsync("moscow");

        time.Advance(TimeSpan.FromMinutes(30));
        provider.Fail();
        var result = await service.GetAsync("Moscow");

        Assert.Equal(new WeatherResult(20.0, observedAt, true), result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Failure_ExactlyAtMaxStaleness_StillReturnsLastKnown()
    {
        var (service, provider, time) = Create();
        await service.GetAsync("moscow");

        time.Advance(WeatherService.MaxStaleness);
        provider.Fail();

        Assert.True((await service.GetAsync("moscow")).IsStale);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Failure_TooOld_Throws()
    {
        var (service, provider, time) = Create();
        await service.GetAsync("moscow");

        time.Advance(WeatherService.MaxStaleness + TimeSpan.FromTicks(1));
        provider.Fail();

        var ex = await Assert.ThrowsAsync<WeatherUnavailableException>(() => service.GetAsync("moscow"));
        Assert.Equal("moscow", ex.City);
        Assert.IsType<HttpRequestException>(ex.InnerException);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Failure_NothingKnown_Throws()
    {
        var (service, provider, _) = Create();
        provider.Fail();
        await Assert.ThrowsAsync<WeatherUnavailableException>(() => service.GetAsync("moscow"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OtherCitysValue_IsNotUsed()
    {
        var (service, provider, _) = Create();
        await service.GetAsync("moscow");
        provider.Fail();

        await Assert.ThrowsAsync<WeatherUnavailableException>(() => service.GetAsync("kazan"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SynchronousThrow_IsAFailure()
    {
        var (service, provider, _) = Create();
        await service.GetAsync("moscow");
        provider.Handler = (_, _) => throw new InvalidOperationException("sync");

        Assert.True((await service.GetAsync("moscow")).IsStale);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Failure_DoesNotEraseLastKnown()
    {
        var (service, provider, _) = Create();
        await service.GetAsync("moscow");
        provider.Fail();

        await service.GetAsync("moscow");
        var again = await service.GetAsync("moscow");

        Assert.True(again.IsStale);
        Assert.Equal(20.0, again.Temperature);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Hanging_IgnoringToken_TimesOut_ReturnsStale()
    {
        var (service, provider, _) = Create();
        await service.GetAsync("moscow");
        provider.Hang();

        var sw = Stopwatch.StartNew();
        var result = await service.GetAsync("moscow");

        Assert.True(result.IsStale);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(3), $"took {sw.Elapsed}");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Timeout_NothingKnown_InnerIsTimeoutException()
    {
        var (service, provider, _) = Create();
        provider.Hang();

        var ex = await Assert.ThrowsAsync<WeatherUnavailableException>(() => service.GetAsync("moscow"));
        Assert.IsType<TimeoutException>(ex.InnerException);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ProviderToken_IsCancelledOnTimeout()
    {
        var (service, provider, _) = Create();
        provider.Handler = async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return 0; };

        await Assert.ThrowsAsync<WeatherUnavailableException>(() => service.GetAsync("moscow"));
        Assert.True(provider.LastToken.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancellation_Throws_EvenWithLastKnown()
    {
        var (service, provider, _) = Create(TimeSpan.FromSeconds(30));
        await service.GetAsync("moscow");
        provider.Hang();
        using var cts = new CancellationTokenSource();

        var task = service.GetAsync("moscow", cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentCalls_AreSafe()
    {
        var (service, provider, _) = Create();
        var n = 0;
        provider.Handler = async (_, _) =>
        {
            await Task.Yield();
            return Interlocked.Increment(ref n) % 3 == 0 ? throw new HttpRequestException() : 10.0;
        };
        await service.GetAsync("moscow");

        var results = await Task.WhenAll(Enumerable.Range(0, 100).Select(i => Task.Run(() => service.GetAsync("moscow"))));
        Assert.All(results, r => Assert.Equal(10.0, r.Temperature));
    }
}
