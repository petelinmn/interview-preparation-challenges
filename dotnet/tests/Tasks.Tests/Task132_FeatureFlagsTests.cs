using Tasks.InterviewTasks.Task132_FeatureFlags;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task132_FeatureFlagsTests
{
    private sealed class FakeSource : IFlagSource
    {
        public int Calls;
        public Dictionary<string, FlagConfig> Flags = new();
        public Exception? Error;
        public TaskCompletionSource? Gate;
        public CancellationToken LastToken;

        public async Task<IReadOnlyDictionary<string, FlagConfig>> LoadAsync(CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            LastToken = ct;
            if (Gate is not null) await Gate.Task;
            if (Error is not null) throw Error;
            return new Dictionary<string, FlagConfig>(Flags);
        }
    }

    private static FlagConfig On(int percent = 100, params long[] allow) => new(true, percent, allow);

    private readonly FakeSource _source = new();
    private readonly ManualTimeProvider _time = new();

    private FeatureFlags Create(TimeSpan? ttl = null) => new(_source, _time, ttl ?? TimeSpan.FromSeconds(30));

    [Fact(Timeout = 10_000)]
    public async Task Constructor_ValidatesTtl()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FeatureFlags(_source, _time, TimeSpan.Zero));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Create().IsEnabledAsync("", 1));
    }

    [Fact(Timeout = 10_000)]
    public async Task UnknownAndDisabledFlags_AreOff()
    {
        _source.Flags["off"] = new FlagConfig(false, 100, [1]);
        var flags = Create();

        Assert.False(await flags.IsEnabledAsync("missing", 1));
        Assert.False(await flags.IsEnabledAsync("off", 1));
    }

    [Fact(Timeout = 10_000)]
    public async Task AllowList_BeatsPercent()
    {
        _source.Flags["f"] = On(0, 7);
        var flags = Create();

        Assert.True(await flags.IsEnabledAsync("f", 7));
        Assert.False(await flags.IsEnabledAsync("f", 8));
    }

    [Fact(Timeout = 10_000)]
    public async Task ZeroAndHundredPercent()
    {
        _source.Flags["none"] = On(0);
        _source.Flags["all"] = On(100);
        var flags = Create();

        for (long user = 0; user < 200; user++)
        {
            Assert.False(await flags.IsEnabledAsync("none", user));
            Assert.True(await flags.IsEnabledAsync("all", user));
        }
    }

    [Fact(Timeout = 10_000)]
    public async Task Rollout_IsStable_Monotonic_AndRoughlyProportional()
    {
        _source.Flags["f10"] = On(10);
        _source.Flags["f50"] = On(50);
        var flags = Create();

        var on10 = new List<long>();
        var on50 = new List<long>();
        for (long user = 1; user <= 2000; user++)
        {
            var first = await flags.IsEnabledAsync("f50", user);
            Assert.Equal(first, await flags.IsEnabledAsync("f50", user));
            if (first) on50.Add(user);
            if (await flags.IsEnabledAsync("f10", user)) on10.Add(user);
        }

        Assert.InRange(on50.Count, 850, 1150);
        Assert.InRange(on10.Count, 100, 300);
    }

    [Fact(Timeout = 10_000)]
    public async Task SamePercentFlagKeepsMonotonicity()
    {
        // Один флаг: при росте процента включённые остаются включёнными.
        var small = new HashSet<long>();
        var large = new HashSet<long>();
        for (var step = 0; step < 2; step++)
        {
            _source.Flags["f"] = On(step == 0 ? 10 : 50);
            var flags = Create();
            for (long user = 1; user <= 1000; user++)
                if (await flags.IsEnabledAsync("f", user))
                    (step == 0 ? small : large).Add(user);
        }

        Assert.True(small.IsSubsetOf(large));
        Assert.True(large.Count > small.Count);
    }

    [Fact(Timeout = 10_000)]
    public async Task DifferentFlags_GetDifferentAudiences()
    {
        _source.Flags["a"] = On(30);
        _source.Flags["b"] = On(30);
        var flags = Create();

        var a = new HashSet<long>();
        var b = new HashSet<long>();
        for (long user = 1; user <= 1000; user++)
        {
            if (await flags.IsEnabledAsync("a", user)) a.Add(user);
            if (await flags.IsEnabledAsync("b", user)) b.Add(user);
        }

        Assert.False(a.SetEquals(b));
    }

    [Fact(Timeout = 10_000)]
    public async Task Rollout_SameResultInAnotherInstance()
    {
        _source.Flags["f"] = On(40);
        var one = Create();
        var two = Create();

        for (long user = 1; user <= 300; user++)
            Assert.Equal(await one.IsEnabledAsync("f", user), await two.IsEnabledAsync("f", user));
    }

    [Fact(Timeout = 10_000)]
    public async Task Config_IsCached_UntilTtl()
    {
        _source.Flags["f"] = On(100);
        var flags = Create(TimeSpan.FromSeconds(30));

        await flags.IsEnabledAsync("f", 1);
        _time.Advance(TimeSpan.FromSeconds(29));
        await flags.IsEnabledAsync("f", 2);
        Assert.Equal(1, _source.Calls);

        _time.Advance(TimeSpan.FromSeconds(1)); // ровно ttl
        await flags.IsEnabledAsync("f", 3);
        Assert.Equal(2, _source.Calls);
    }

    [Fact(Timeout = 10_000)]
    public async Task ChangesAreVisible_AfterReload()
    {
        _source.Flags["f"] = On(100);
        var flags = Create();
        Assert.True(await flags.IsEnabledAsync("f", 1));

        _source.Flags["f"] = new FlagConfig(false, 100, []);
        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.False(await flags.IsEnabledAsync("f", 1));
    }

    [Fact(Timeout = 10_000)]
    public async Task ConcurrentCallers_ShareOneLoad()
    {
        _source.Flags["f"] = On(100);
        _source.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var flags = Create();

        var tasks = Enumerable.Range(0, 20).Select(i => flags.IsEnabledAsync("f", i)).ToArray();
        await TestWait.Until(() => _source.Calls >= 1);
        await Task.Delay(50);
        _source.Gate.SetResult();
        var results = await Task.WhenAll(tasks);

        Assert.All(results, Assert.True);
        Assert.Equal(1, _source.Calls);
    }

    [Fact(Timeout = 10_000)]
    public async Task OneCallerCancelling_DoesNotAffectOthers()
    {
        _source.Flags["f"] = On(100);
        _source.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var flags = Create();
        using var cts = new CancellationTokenSource();

        var cancelled = flags.IsEnabledAsync("f", 1, cts.Token);
        var patient = flags.IsEnabledAsync("f", 2);
        await TestWait.Until(() => _source.Calls >= 1);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        Assert.False(_source.LastToken.IsCancellationRequested);

        _source.Gate.SetResult();
        Assert.True(await patient);
        Assert.Equal(1, _source.Calls);
    }

    [Fact(Timeout = 10_000)]
    public async Task ReloadFailure_UsesStaleConfig_AndRetriesNextTime()
    {
        _source.Flags["f"] = On(100);
        var flags = Create();
        Assert.True(await flags.IsEnabledAsync("f", 1));

        _time.Advance(TimeSpan.FromMinutes(1));
        _source.Error = new InvalidOperationException("settings down");

        Assert.True(await flags.IsEnabledAsync("f", 1));
        Assert.True(await flags.IsEnabledAsync("f", 1));
        Assert.Equal(3, _source.Calls); // каждый вопрос снова пробует загрузить

        _source.Error = null;
        _source.Flags["f"] = new FlagConfig(false, 0, []);
        Assert.False(await flags.IsEnabledAsync("f", 1));
    }

    [Fact(Timeout = 10_000)]
    public async Task FirstLoadFailure_Throws_AndNextCallRetries()
    {
        _source.Flags["f"] = On(100);
        _source.Error = new InvalidOperationException("settings down");
        var flags = Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() => flags.IsEnabledAsync("f", 1));

        _source.Error = null;
        Assert.True(await flags.IsEnabledAsync("f", 1));
        Assert.Equal(2, _source.Calls);
    }
}
