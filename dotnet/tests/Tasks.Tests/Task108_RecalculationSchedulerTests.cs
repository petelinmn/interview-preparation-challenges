using System.Collections.Concurrent;
using Tasks.InterviewTasks.Task108_Coalescing;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task108_RecalculationSchedulerTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    /// <summary>Каждый вызов Recalculate ждёт, пока тест его не завершит.</summary>
    private sealed class GatedRecalculator : IRecalculator
    {
        private readonly ConcurrentDictionary<string, int> _inside = new();
        private readonly List<(string Tenant, TaskCompletionSource Gate)> _calls = [];

        public bool Overlap { get; private set; }
        public Func<string, int, Task>? Override { get; set; }

        public int Count(string tenant) { lock (_calls) return _calls.Count(c => c.Tenant == tenant); }

        public Task Recalculate(string tenantId)
        {
            int index;
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_calls)
            {
                index = _calls.Count(c => c.Tenant == tenantId);
                _calls.Add((tenantId, gate));
            }

            if (Override is not null)
                return Override(tenantId, index);

            if (_inside.AddOrUpdate(tenantId, 1, (_, c) => c + 1) > 1)
                Overlap = true;
            return gate.Task.ContinueWith(t =>
            {
                _inside.AddOrUpdate(tenantId, 0, (_, c) => c - 1);
                t.GetAwaiter().GetResult();
            }, TaskScheduler.Default);
        }

        public void Complete(string tenant, int index, Exception? error = null)
        {
            TaskCompletionSource gate;
            // Решение может запускать пересчёт асинхронно: ждём, пока вызов появится.
            if (!SpinWait.SpinUntil(() => Count(tenant) > index, TestWait.Short))
                throw new TimeoutException($"Recalculate #{index} for {tenant} was not called");
            lock (_calls) gate = _calls.Where(c => c.Tenant == tenant).ElementAt(index).Gate;
            if (error is null) gate.SetResult(); else gate.SetException(error);
        }
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new RecalculationScheduler(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyTenant_Throws()
    {
        var scheduler = new RecalculationScheduler(new GatedRecalculator());

        await Assert.ThrowsAnyAsync<ArgumentException>(() => scheduler.RequestAsync(""));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => scheduler.RequestAsync(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task IdleRequest_StartsImmediately_CompletesWithThatRun()
    {
        var recalc = new GatedRecalculator();
        var scheduler = new RecalculationScheduler(recalc);

        var request = scheduler.RequestAsync("t1");

        await TestWait.Until(() => recalc.Count("t1") == 1);
        Assert.False(request.IsCompleted);

        recalc.Complete("t1", 0);
        await request.WaitAsync(Short);
        await TestWait.Until(() => scheduler.TrackedTenants == 0, "state should be removed when idle");
        Assert.Equal(1, recalc.Count("t1"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RequestsDuringRun_AreCoalescedIntoOneNextRun()
    {
        var recalc = new GatedRecalculator();
        var scheduler = new RecalculationScheduler(recalc);

        var first = scheduler.RequestAsync("t1");
        var during = Enumerable.Range(0, 50).Select(_ => scheduler.RequestAsync("t1")).ToArray();

        await TestWait.Until(() => recalc.Count("t1") == 1);
        await Task.Delay(20);
        Assert.Equal(1, recalc.Count("t1"));

        recalc.Complete("t1", 0);
        await first.WaitAsync(Short);

        await TestWait.Until(() => recalc.Count("t1") == 2, "one follow-up run should start");
        Assert.All(during, t => Assert.False(t.IsCompleted, "must wait for the run that started after the request"));

        recalc.Complete("t1", 1);
        await Task.WhenAll(during).WaitAsync(Short);

        await TestWait.Until(() => scheduler.TrackedTenants == 0);
        Assert.Equal(2, recalc.Count("t1"));
        Assert.False(recalc.Overlap);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RequestAfterCompletion_StartsNewRun()
    {
        var recalc = new GatedRecalculator();
        var scheduler = new RecalculationScheduler(recalc);

        var a = scheduler.RequestAsync("t1");
        recalc.Complete("t1", 0);
        await a.WaitAsync(Short);
        await TestWait.Until(() => scheduler.TrackedTenants == 0);

        var b = scheduler.RequestAsync("t1");
        await TestWait.Until(() => recalc.Count("t1") == 2);
        recalc.Complete("t1", 1);
        await b.WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DifferentTenants_RunInParallel()
    {
        var recalc = new GatedRecalculator();
        var scheduler = new RecalculationScheduler(recalc);

        var a = scheduler.RequestAsync("a");
        var b = scheduler.RequestAsync("b");

        await TestWait.Until(() => recalc.Count("a") == 1 && recalc.Count("b") == 1, "tenants should run in parallel");
        Assert.Equal(2, scheduler.TrackedTenants);

        recalc.Complete("b", 0);
        await b.WaitAsync(Short);
        Assert.False(a.IsCompleted);

        recalc.Complete("a", 0);
        await a.WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedRun_FailsItsRequests_PendingStillRun()
    {
        var recalc = new GatedRecalculator();
        var scheduler = new RecalculationScheduler(recalc);

        var first = scheduler.RequestAsync("t1");
        var pending = scheduler.RequestAsync("t1");

        recalc.Complete("t1", 0, new TimeoutException());
        await Assert.ThrowsAsync<TimeoutException>(() => first.WaitAsync(Short));

        await TestWait.Until(() => recalc.Count("t1") == 2);
        recalc.Complete("t1", 1);
        await pending.WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailureOfFollowUpRun_GoesToPendingRequests()
    {
        var recalc = new GatedRecalculator();
        var scheduler = new RecalculationScheduler(recalc);

        var first = scheduler.RequestAsync("t1");
        var p1 = scheduler.RequestAsync("t1");
        var p2 = scheduler.RequestAsync("t1");

        recalc.Complete("t1", 0);
        await first.WaitAsync(Short);
        await TestWait.Until(() => recalc.Count("t1") == 2);

        recalc.Complete("t1", 1, new InvalidOperationException());
        await Assert.ThrowsAsync<InvalidOperationException>(() => p1.WaitAsync(Short));
        await Assert.ThrowsAsync<InvalidOperationException>(() => p2.WaitAsync(Short));
        await TestWait.Until(() => scheduler.TrackedTenants == 0);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SyncThrowingRecalculator_IsHandled()
    {
        var recalc = new GatedRecalculator
        {
            Override = (_, index) => index == 0 ? throw new InvalidOperationException() : Task.CompletedTask,
        };
        var scheduler = new RecalculationScheduler(recalc);

        await Assert.ThrowsAsync<InvalidOperationException>(() => scheduler.RequestAsync("t1").WaitAsync(Short));
        await scheduler.RequestAsync("t1").WaitAsync(Short);
        Assert.Equal(0, scheduler.TrackedTenants);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Stress_NoOverlap_EveryRequestServed_NoLeak()
    {
        var calls = 0;
        var inside = 0;
        var overlap = false;
        var recalc = new GatedRecalculator
        {
            Override = async (_, _) =>
            {
                Interlocked.Increment(ref calls);
                if (Interlocked.Increment(ref inside) > 1) overlap = true;
                await Task.Delay(1);
                Interlocked.Decrement(ref inside);
            },
        };
        var scheduler = new RecalculationScheduler(recalc);

        // Task.Run разворачивает вложенную задачу: ждём сами запросы.
        await Task.WhenAll(Enumerable.Range(0, 500)
            .Select(_ => Task.Run(() => scheduler.RequestAsync("t1")))).WaitAsync(Short);

        Assert.False(overlap);
        Assert.True(calls < 500, $"requests should be coalesced, got {calls} runs");
        await TestWait.Until(() => scheduler.TrackedTenants == 0);
    }
}
