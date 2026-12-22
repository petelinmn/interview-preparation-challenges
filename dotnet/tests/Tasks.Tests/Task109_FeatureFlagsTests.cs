using Tasks.InterviewTasks.Task109_StaleWhileRevalidate;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task109_FeatureFlagsTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;
    private static readonly TimeSpan Refresh = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaxStale = TimeSpan.FromMinutes(10);

    private readonly ManualTimeProvider _time = new();

    /// <summary>Каждая загрузка ждёт, пока тест её не завершит.</summary>
    private sealed class GatedSource : IFlagSource
    {
        private readonly List<TaskCompletionSource<IReadOnlyDictionary<string, bool>>> _loads = [];

        public CancellationToken LastToken;

        public int Loads { get { lock (_loads) return _loads.Count; } }

        public Task<IReadOnlyDictionary<string, bool>> LoadAll(CancellationToken cancellationToken)
        {
            LastToken = cancellationToken;
            var tcs = new TaskCompletionSource<IReadOnlyDictionary<string, bool>>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_loads) _loads.Add(tcs);
            return tcs.Task;
        }

        public async Task Complete(int index, params (string Name, bool On)[] flags)
        {
            await TestWait.Until(() => Loads > index, $"load #{index} was not started");
            TaskCompletionSource<IReadOnlyDictionary<string, bool>> tcs;
            lock (_loads) tcs = _loads[index];
            tcs.SetResult(flags.ToDictionary(f => f.Name, f => f.On));
        }

        public async Task Fail(int index, Exception error)
        {
            await TestWait.Until(() => Loads > index, $"load #{index} was not started");
            TaskCompletionSource<IReadOnlyDictionary<string, bool>> tcs;
            lock (_loads) tcs = _loads[index];
            tcs.SetException(error);
        }
    }

    private FeatureFlags Create(IFlagSource source) => new(source, Refresh, MaxStale, _time);

    /// <summary>Загружает начальные флаги: new-ui = on.</summary>
    private async Task<(FeatureFlags Flags, GatedSource Source)> Loaded()
    {
        var source = new GatedSource();
        var flags = Create(source);
        var first = flags.IsEnabledAsync("new-ui");
        await source.Complete(0, ("new-ui", true));
        Assert.True(await first.WaitAsync(Short));
        return (flags, source);
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var source = new GatedSource();
        Assert.Throws<ArgumentNullException>(() => new FeatureFlags(null!, Refresh, MaxStale));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FeatureFlags(source, TimeSpan.Zero, MaxStale));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FeatureFlags(source, Refresh, Refresh - TimeSpan.FromSeconds(1)));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyFlag_Throws()
    {
        var flags = Create(new GatedSource());

        await Assert.ThrowsAnyAsync<ArgumentException>(() => flags.IsEnabledAsync(""));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => flags.IsEnabledAsync(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FirstCalls_WaitForOneSharedLoad()
    {
        var source = new GatedSource();
        var flags = Create(source);

        var calls = Enumerable.Range(0, 20).Select(_ => flags.IsEnabledAsync("new-ui")).ToArray();
        await TestWait.Until(() => source.Loads == 1);
        Assert.All(calls, c => Assert.False(c.IsCompleted));

        await source.Complete(0, ("new-ui", true));

        Assert.All(await Task.WhenAll(calls).WaitAsync(Short), r => Assert.True(r));
        Assert.Equal(1, source.Loads);
        Assert.False(source.LastToken.CanBeCanceled, "the shared load must not use a caller's token");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UnknownFlag_IsFalse_NamesAreCaseInsensitive()
    {
        var (flags, _) = await Loaded();

        Assert.True(await flags.IsEnabledAsync("NEW-UI"));
        Assert.False(await flags.IsEnabledAsync("missing"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FreshData_NoReload()
    {
        var (flags, source) = await Loaded();

        _time.Advance(Refresh - TimeSpan.FromSeconds(1));
        Assert.True(await flags.IsEnabledAsync("new-ui"));
        await Task.Delay(30);

        Assert.Equal(1, source.Loads);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task StaleData_ReturnedImmediately_OneBackgroundRefresh()
    {
        var (flags, source) = await Loaded();
        _time.Advance(Refresh);

        // Ответ сразу, хотя загрузка висит.
        Assert.True(await flags.IsEnabledAsync("new-ui").WaitAsync(Short));
        Assert.True(await flags.IsEnabledAsync("new-ui").WaitAsync(Short));
        await TestWait.Until(() => source.Loads == 2, "background refresh should start");
        await Task.Delay(30);
        Assert.Equal(2, source.Loads);

        await source.Complete(1, ("new-ui", false));
        await TestWait.Until(() => !flags.IsEnabledAsync("new-ui").Result, "new data should be used after refresh");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RefreshedData_AgeCountsFromRefresh()
    {
        var (flags, source) = await Loaded();
        _time.Advance(Refresh);
        await flags.IsEnabledAsync("new-ui");
        await source.Complete(1, ("new-ui", false));
        await TestWait.Until(() => !flags.IsEnabledAsync("new-ui").Result);

        _time.Advance(Refresh - TimeSpan.FromSeconds(1));
        await flags.IsEnabledAsync("new-ui");
        await Task.Delay(30);
        Assert.Equal(2, source.Loads);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task BackgroundFailure_KeepsOldData_NextCallRetries()
    {
        var (flags, source) = await Loaded();
        _time.Advance(Refresh);

        Assert.True(await flags.IsEnabledAsync("new-ui"));
        await source.Fail(1, new HttpRequestException("config down"));

        // Старые данные на месте, и следующий вызов пробует снова.
        await TestWait.Until(() => flags.IsEnabledAsync("new-ui").Result && source.Loads == 3,
            "should keep old value and retry refresh");
        await source.Complete(2, ("new-ui", false));
        await TestWait.Until(() => !flags.IsEnabledAsync("new-ui").Result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task TooOld_CallerWaits_AndFailureIsThrown()
    {
        var (flags, source) = await Loaded();
        _time.Advance(MaxStale);

        var call = flags.IsEnabledAsync("new-ui");
        await TestWait.Until(() => source.Loads == 2);
        Assert.False(call.IsCompleted);

        await source.Fail(1, new HttpRequestException());
        await Assert.ThrowsAsync<HttpRequestException>(() => call.WaitAsync(Short));

        var retry = flags.IsEnabledAsync("new-ui");
        await source.Complete(2, ("new-ui", false));
        Assert.False(await retry.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task TooOld_JoinsRefreshAlreadyInProgress()
    {
        var (flags, source) = await Loaded();
        _time.Advance(Refresh);
        await flags.IsEnabledAsync("new-ui"); // запустило фоновое обновление
        await TestWait.Until(() => source.Loads == 2);

        _time.Advance(MaxStale);
        var call = flags.IsEnabledAsync("new-ui");
        await Task.Delay(30);
        Assert.False(call.IsCompleted);
        Assert.Equal(2, source.Loads);

        await source.Complete(1, ("new-ui", false));
        Assert.False(await call.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task InitialFailure_IsNotCached()
    {
        var source = new GatedSource();
        var flags = Create(source);

        var a = flags.IsEnabledAsync("x");
        var b = flags.IsEnabledAsync("x");
        await source.Fail(0, new TimeoutException());

        await Assert.ThrowsAsync<TimeoutException>(() => a.WaitAsync(Short));
        await Assert.ThrowsAsync<TimeoutException>(() => b.WaitAsync(Short));

        var c = flags.IsEnabledAsync("x");
        await source.Complete(1, ("x", true));
        Assert.True(await c.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancelingOneWaiter_DoesNotAffectOthers()
    {
        var source = new GatedSource();
        var flags = Create(source);
        using var cts = new CancellationTokenSource();

        var canceled = flags.IsEnabledAsync("x", cts.Token);
        var other = flags.IsEnabledAsync("x");
        await TestWait.Until(() => source.Loads == 1);

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled.WaitAsync(Short));

        await source.Complete(0, ("x", true));
        Assert.True(await other.WaitAsync(Short));
        Assert.Equal(1, source.Loads);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceled_NoLoad()
    {
        var source = new GatedSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Create(source).IsEnabledAsync("x", new CancellationToken(canceled: true)));
        await Task.Delay(30);
        Assert.Equal(0, source.Loads);
    }
}
