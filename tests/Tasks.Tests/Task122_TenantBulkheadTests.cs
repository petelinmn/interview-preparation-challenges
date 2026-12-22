using System.Collections.Concurrent;
using Tasks.InterviewTasks.Task122_TenantBulkhead;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task122_TenantBulkheadTests
{
    private const int TimeoutMs = 10_000;

    /// <summary>Действия, которыми управляет тест: каждое ждёт своего сигнала.</summary>
    private sealed class Work
    {
        private readonly ConcurrentDictionary<string, TaskCompletionSource<int>> _gates = new();
        private int _running;
        private int _maxRunning;
        public readonly ConcurrentQueue<string> Started = new();
        public readonly ConcurrentDictionary<string, int> RunningPerTenant = new();
        public readonly ConcurrentDictionary<string, int> MaxPerTenant = new();

        public int Running => Volatile.Read(ref _running);
        public int MaxRunning => Volatile.Read(ref _maxRunning);

        public Func<CancellationToken, Task<int>> Action(string tenant, string id) => async ct =>
        {
            Started.Enqueue(id);
            var now = Interlocked.Increment(ref _running);
            InterlockedMax(ref _maxRunning, now);
            var perTenant = RunningPerTenant.AddOrUpdate(tenant, 1, (_, v) => v + 1);
            MaxPerTenant.AddOrUpdate(tenant, perTenant, (_, v) => Math.Max(v, perTenant));
            try
            {
                return await Gate(id).Task.WaitAsync(ct);
            }
            finally
            {
                RunningPerTenant.AddOrUpdate(tenant, 0, (_, v) => v - 1);
                Interlocked.Decrement(ref _running);
            }
        };

        public TaskCompletionSource<int> Gate(string id) =>
            _gates.GetOrAdd(id, _ => new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously));

        public bool HasStarted(string id) => Started.Contains(id);

        private static void InterlockedMax(ref int target, int value)
        {
            int current;
            while ((current = Volatile.Read(ref target)) < value &&
                   Interlocked.CompareExchange(ref target, value, current) != current) { }
        }
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TenantBulkhead(0, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TenantBulkhead(1, -1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TenantBulkhead(1, 1, 0));
        _ = new TenantBulkhead(1, 0, 1);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ValidatesArguments()
    {
        var bulkhead = new TenantBulkhead(1, 1, 1);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bulkhead.ExecuteAsync("", _ => Task.FromResult(1)));
        await Assert.ThrowsAsync<ArgumentNullException>(() => bulkhead.ExecuteAsync<int>("a", null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReturnsResult_PassesToken()
    {
        using var cts = new CancellationTokenSource();
        CancellationToken seen = default;

        var result = await new TenantBulkhead(1, 0, 1).ExecuteAsync("a", ct => { seen = ct; return Task.FromResult(42); }, cts.Token);

        Assert.Equal(42, result);
        Assert.Equal(cts.Token, seen);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task PerTenantLimit_IsRespected()
    {
        var bulkhead = new TenantBulkhead(maxConcurrentPerTenant: 2, maxQueuePerTenant: 10, maxConcurrentTotal: 10);
        var work = new Work();

        var tasks = Enumerable.Range(0, 6).Select(i => bulkhead.ExecuteAsync("a", work.Action("a", "a" + i))).ToArray();

        await TestWait.Until(() => work.Running == 2);
        await Task.Delay(50);
        Assert.Equal(2, work.Running);

        for (var i = 0; i < 6; i++)
            work.Gate("a" + i).SetResult(i);
        var results = await Task.WhenAll(tasks);
        Assert.Equal([0, 1, 2, 3, 4, 5], results);
        Assert.Equal(2, work.MaxPerTenant["a"]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task GlobalLimit_IsRespected()
    {
        var bulkhead = new TenantBulkhead(maxConcurrentPerTenant: 2, maxQueuePerTenant: 5, maxConcurrentTotal: 3);
        var work = new Work();

        var tasks = new[] { "a", "b", "c" }
            .SelectMany(t => Enumerable.Range(0, 2).Select(i => bulkhead.ExecuteAsync(t, work.Action(t, t + i))))
            .ToArray();

        await TestWait.Until(() => work.Running == 3);
        await Task.Delay(50);
        Assert.Equal(3, work.Running);

        foreach (var t in new[] { "a", "b", "c" })
            for (var i = 0; i < 2; i++)
                work.Gate(t + i).SetResult(0);
        await Task.WhenAll(tasks);
        Assert.Equal(3, work.MaxRunning);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task QueueFull_RejectsImmediately_ActionNotCalled()
    {
        var bulkhead = new TenantBulkhead(maxConcurrentPerTenant: 1, maxQueuePerTenant: 2, maxConcurrentTotal: 10);
        var work = new Work();

        var running = bulkhead.ExecuteAsync("a", work.Action("a", "run"));
        var q1 = bulkhead.ExecuteAsync("a", work.Action("a", "q1"));
        var q2 = bulkhead.ExecuteAsync("a", work.Action("a", "q2"));
        await TestWait.Until(() => work.HasStarted("run"));

        var called = false;
        var ex = await Assert.ThrowsAsync<BulkheadRejectedException>(() =>
            bulkhead.ExecuteAsync("a", _ => { called = true; return Task.FromResult(0); }));

        Assert.Equal("a", ex.Tenant);
        Assert.False(called);

        work.Gate("run").SetResult(0);
        work.Gate("q1").SetResult(0);
        work.Gate("q2").SetResult(0);
        await Task.WhenAll(running, q1, q2);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ZeroQueue_RejectsWhenSlotsBusy()
    {
        var bulkhead = new TenantBulkhead(maxConcurrentPerTenant: 1, maxQueuePerTenant: 0, maxConcurrentTotal: 10);
        var work = new Work();

        var running = bulkhead.ExecuteAsync("a", work.Action("a", "run"));
        await Assert.ThrowsAsync<BulkheadRejectedException>(() => bulkhead.ExecuteAsync("a", _ => Task.FromResult(0)));

        work.Gate("run").SetResult(0);
        await running;
        Assert.Equal(5, await bulkhead.ExecuteAsync("a", _ => Task.FromResult(5)));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OverloadedTenant_DoesNotBlockOthers()
    {
        var bulkhead = new TenantBulkhead(maxConcurrentPerTenant: 2, maxQueuePerTenant: 3, maxConcurrentTotal: 3);
        var work = new Work();

        // Клиент A забивает свои слоты и очередь.
        var aTasks = Enumerable.Range(0, 5).Select(i => bulkhead.ExecuteAsync("a", work.Action("a", "a" + i))).ToArray();
        await TestWait.Until(() => work.Running == 2);
        await Assert.ThrowsAsync<BulkheadRejectedException>(() => bulkhead.ExecuteAsync("a", _ => Task.FromResult(0)));

        // Клиент B получает третий общий слот сразу.
        var b = bulkhead.ExecuteAsync("b", work.Action("b", "b0"));
        await TestWait.Until(() => work.HasStarted("b0"));
        work.Gate("b0").SetResult(7);
        Assert.Equal(7, await b);

        for (var i = 0; i < 5; i++)
            work.Gate("a" + i).SetResult(i);
        await Task.WhenAll(aTasks);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ActionException_Propagates_SlotsReleased()
    {
        var bulkhead = new TenantBulkhead(1, 0, 1);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            bulkhead.ExecuteAsync<int>("a", _ => Task.FromException<int>(new InvalidOperationException())));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            bulkhead.ExecuteAsync<int>("a", _ => throw new InvalidOperationException("sync")));

        Assert.Equal(1, await bulkhead.ExecuteAsync("a", _ => Task.FromResult(1)));
        Assert.Equal(1, await bulkhead.ExecuteAsync("b", _ => Task.FromResult(1)));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancelWhileQueued_FreesQueueSpot()
    {
        var bulkhead = new TenantBulkhead(maxConcurrentPerTenant: 1, maxQueuePerTenant: 1, maxConcurrentTotal: 10);
        var work = new Work();
        using var cts = new CancellationTokenSource();

        var running = bulkhead.ExecuteAsync("a", work.Action("a", "run"));
        await TestWait.Until(() => work.HasStarted("run"));
        var queued = bulkhead.ExecuteAsync("a", work.Action("a", "queued"), cts.Token);

        await Assert.ThrowsAsync<BulkheadRejectedException>(() => bulkhead.ExecuteAsync("a", _ => Task.FromResult(0)));

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => queued);
        Assert.False(work.HasStarted("queued"));

        var next = bulkhead.ExecuteAsync("a", work.Action("a", "next"));
        work.Gate("run").SetResult(0);
        await running;
        await TestWait.Until(() => work.HasStarted("next"));
        work.Gate("next").SetResult(1);
        Assert.Equal(1, await next);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancelWhileWaitingGlobalSlot_ReleasesTenantSlot()
    {
        var bulkhead = new TenantBulkhead(maxConcurrentPerTenant: 1, maxQueuePerTenant: 1, maxConcurrentTotal: 1);
        var work = new Work();
        using var cts = new CancellationTokenSource();

        var other = bulkhead.ExecuteAsync("other", work.Action("other", "o"));
        await TestWait.Until(() => work.HasStarted("o"));

        // У "a" свой слот свободен, но общего нет.
        var waiting = bulkhead.ExecuteAsync("a", work.Action("a", "a0"), cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);

        work.Gate("o").SetResult(0);
        await other;

        Assert.Equal(3, await bulkhead.ExecuteAsync("a", _ => Task.FromResult(3)).WaitAsync(TestWait.Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task IdleTenants_AreRemoved()
    {
        var bulkhead = new TenantBulkhead(2, 10, 4);

        await Task.WhenAll(Enumerable.Range(0, 50).Select(i => Task.Run(() =>
            bulkhead.ExecuteAsync("t" + (i % 10), async _ => { await Task.Yield(); return i; }))));

        Assert.Equal(0, bulkhead.TrackedTenants);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RejectedOrCancelled_LeaveNoState()
    {
        var bulkhead = new TenantBulkhead(1, 0, 1);
        var work = new Work();
        using var cts = new CancellationTokenSource();

        var running = bulkhead.ExecuteAsync("a", work.Action("a", "run"));
        await TestWait.Until(() => work.HasStarted("run"));
        await Assert.ThrowsAsync<BulkheadRejectedException>(() => bulkhead.ExecuteAsync("a", _ => Task.FromResult(0)));

        var cancelled = bulkhead.ExecuteAsync("b", work.Action("b", "b"), cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);

        work.Gate("run").SetResult(0);
        await running;
        Assert.Equal(0, bulkhead.TrackedTenants);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Stress_LimitsHold()
    {
        var bulkhead = new TenantBulkhead(maxConcurrentPerTenant: 2, maxQueuePerTenant: 100, maxConcurrentTotal: 5);
        var running = 0;
        var maxRunning = 0;
        var perTenant = new ConcurrentDictionary<string, int>();
        var violations = 0;

        await Task.WhenAll(Enumerable.Range(0, 200).Select(i => Task.Run(async () =>
        {
            var tenant = "t" + (i % 4);
            await bulkhead.ExecuteAsync(tenant, async _ =>
            {
                var now = Interlocked.Increment(ref running);
                if (now > 5) Interlocked.Increment(ref violations);
                lock (perTenant) maxRunning = Math.Max(maxRunning, now);
                if (perTenant.AddOrUpdate(tenant, 1, (_, v) => v + 1) > 2) Interlocked.Increment(ref violations);
                await Task.Delay(1);
                perTenant.AddOrUpdate(tenant, 0, (_, v) => v - 1);
                Interlocked.Decrement(ref running);
                return 0;
            });
        })));

        Assert.Equal(0, violations);
        Assert.Equal(0, bulkhead.TrackedTenants);
    }
}
