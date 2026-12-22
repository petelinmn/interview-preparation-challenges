using System.Collections.Concurrent;
using Tasks.InterviewTasks.Task123_WriteBehindCounter;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task123_ViewCounterTests
{
    private const int TimeoutMs = 10_000;

    private sealed class FakeStore : ICounterStore
    {
        public readonly ConcurrentQueue<IReadOnlyDictionary<string, long>> Batches = new();
        public readonly ConcurrentQueue<Dictionary<string, long>> Copies = new();
        public readonly ConcurrentDictionary<string, long> Totals = new();
        public Func<int, Task>? Handler; // номер вызова -> поведение
        private int _calls;
        private int _active;
        public int MaxActive;

        public int Calls => Volatile.Read(ref _calls);

        public async Task AddBatch(IReadOnlyDictionary<string, long> deltas, CancellationToken cancellationToken)
        {
            var n = Interlocked.Increment(ref _calls);
            var active = Interlocked.Increment(ref _active);
            lock (Batches) MaxActive = Math.Max(MaxActive, active);
            try
            {
                Batches.Enqueue(deltas);
                Copies.Enqueue(deltas.ToDictionary());
                if (Handler is not null) await Handler(n);
                foreach (var (key, delta) in deltas)
                    Totals.AddOrUpdate(key, delta, (_, v) => v + delta);
            }
            finally
            {
                Interlocked.Decrement(ref _active);
            }
        }
    }

    private static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new ViewCounter(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ViewCounter(new FakeStore(), 0));
    }

    [Fact]
    public void EmptyKey_Throws()
    {
        var counter = new ViewCounter(new FakeStore());
        Assert.ThrowsAny<ArgumentException>(() => counter.Increment(""));
        Assert.ThrowsAny<ArgumentException>(() => counter.Increment(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Flush_SendsAggregatedDeltas()
    {
        var store = new FakeStore();
        var counter = new ViewCounter(store);

        counter.Increment("a");
        counter.Increment("a");
        counter.Increment("b");
        Assert.Equal(2, counter.PendingKeys);

        await counter.FlushAsync();

        var batch = Assert.Single(store.Copies);
        Assert.Equal(new Dictionary<string, long> { ["a"] = 2, ["b"] = 1 }, batch);
        Assert.Equal(0, counter.PendingKeys);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyFlush_DoesNotCallStore()
    {
        var store = new FakeStore();
        var counter = new ViewCounter(store);

        await counter.FlushAsync();
        counter.Increment("a");
        await counter.FlushAsync();
        await counter.FlushAsync();

        Assert.Equal(1, store.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task IncrementsDuringFlush_GoToNextBatch_SentBatchUnchanged()
    {
        var store = new FakeStore();
        var gate = Gate();
        store.Handler = n => n == 1 ? gate.Task : Task.CompletedTask;
        var counter = new ViewCounter(store);

        counter.Increment("a");
        var flush = counter.FlushAsync();
        await TestWait.Until(() => store.Calls == 1);

        counter.Increment("a");
        counter.Increment("b");
        var firstBatch = store.Batches.Single();
        Assert.Equal(1, firstBatch["a"]);
        Assert.False(firstBatch.ContainsKey("b"));

        gate.SetResult();
        await flush;
        await counter.FlushAsync();

        Assert.Equal(2, store.Totals["a"]);
        Assert.Equal(1, store.Totals["b"]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedFlush_DeltasReturned_MergedWithNew()
    {
        var store = new FakeStore();
        var gate = Gate();
        store.Handler = n => n == 1 ? gate.Task : Task.CompletedTask;
        var counter = new ViewCounter(store);

        counter.Increment("a");
        counter.Increment("a");
        var flush = counter.FlushAsync();
        await TestWait.Until(() => store.Calls == 1);
        counter.Increment("a");
        counter.Increment("c");

        gate.SetException(new TimeoutException("db"));
        await Assert.ThrowsAsync<TimeoutException>(() => flush);
        Assert.Equal(2, counter.PendingKeys);

        await counter.FlushAsync();
        Assert.Equal(new Dictionary<string, long> { ["a"] = 3, ["c"] = 1 }, store.Copies.Last());
        Assert.Equal(3, store.Totals["a"]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentFlushes_RunOneAtATime()
    {
        var store = new FakeStore();
        var gate = Gate();
        store.Handler = n => n == 1 ? gate.Task : Task.CompletedTask;
        var counter = new ViewCounter(store);

        counter.Increment("a");
        var first = counter.FlushAsync();
        await TestWait.Until(() => store.Calls == 1);

        counter.Increment("b");
        var second = counter.FlushAsync();
        await Task.Delay(50);
        Assert.Equal(1, store.Calls);
        Assert.False(second.IsCompleted);

        gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.Equal(2, store.Calls);
        Assert.Equal(1, store.MaxActive);
        Assert.Equal(new Dictionary<string, long> { ["b"] = 1 }, store.Copies.Last());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Flush_CanBeCancelledWhileWaiting()
    {
        var store = new FakeStore();
        var gate = Gate();
        store.Handler = n => n == 1 ? gate.Task : Task.CompletedTask;
        var counter = new ViewCounter(store);
        using var cts = new CancellationTokenSource();

        counter.Increment("a");
        var first = counter.FlushAsync();
        await TestWait.Until(() => store.Calls == 1);

        var second = counter.FlushAsync(cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second);

        gate.SetResult();
        await first;
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReachingMaxKeys_StartsBackgroundFlush_IncrementDoesNotWait()
    {
        var store = new FakeStore();
        var gate = Gate();
        store.Handler = _ => gate.Task;
        var counter = new ViewCounter(store, maxPendingKeys: 3);

        counter.Increment("a");
        counter.Increment("b");
        Assert.Equal(0, store.Calls);
        counter.Increment("c"); // Возвращается сразу, хотя store висит.

        await TestWait.Until(() => store.Calls == 1);
        Assert.Equal(3, store.Batches.Single().Count);

        gate.SetResult();
        await TestWait.Until(() => store.Totals.Count == 3);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OnlyOneBackgroundFlushAtATime()
    {
        var store = new FakeStore();
        var gate = Gate();
        store.Handler = n => n == 1 ? gate.Task : Task.CompletedTask;
        var counter = new ViewCounter(store, maxPendingKeys: 2);

        counter.Increment("a");
        counter.Increment("b");
        await TestWait.Until(() => store.Calls == 1);

        for (var i = 0; i < 20; i++)
            counter.Increment("k" + i);
        await Task.Delay(50);
        Assert.Equal(1, store.Calls);

        gate.SetResult();
        await counter.FlushAsync();
        Assert.Equal(22, store.Totals.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task BackgroundFlushFailure_KeepsData_NotUnobserved()
    {
        var unobserved = 0;
        EventHandler<UnobservedTaskExceptionEventArgs> handler = (_, e) =>
        {
            if (e.Exception.InnerExceptions.Any(x => x.Message == "bg-123"))
                Interlocked.Increment(ref unobserved);
        };
        TaskScheduler.UnobservedTaskException += handler;
        try
        {
            var store = new FakeStore();
            store.Handler = n => n == 1 ? Task.FromException(new TimeoutException("bg-123")) : Task.CompletedTask;
            var counter = new ViewCounter(store, maxPendingKeys: 2);

            counter.Increment("a");
            counter.Increment("b");
            await TestWait.Until(() => store.Calls == 1);
            await TestWait.Until(() => counter.PendingKeys == 2);

            for (var i = 0; i < 3; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                await Task.Delay(20);
            }

            await counter.FlushAsync();
            Assert.Equal(1, store.Totals["a"]);
            Assert.Equal(1, store.Totals["b"]);
            Assert.Equal(0, unobserved);
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= handler;
        }
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Dispose_FlushesRemaining()
    {
        var store = new FakeStore();
        var counter = new ViewCounter(store);
        counter.Increment("a");

        await counter.DisposeAsync();

        Assert.Equal(1, store.Totals["a"]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AfterDispose_IncrementThrows_SecondDisposeNoop()
    {
        var store = new FakeStore();
        var counter = new ViewCounter(store);
        counter.Increment("a");

        await counter.DisposeAsync();
        Assert.Throws<ObjectDisposedException>(() => counter.Increment("a"));

        await counter.DisposeAsync();
        Assert.Equal(1, store.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Dispose_PropagatesFinalFlushError()
    {
        var store = new FakeStore { Handler = _ => Task.FromException(new TimeoutException("db")) };
        var counter = new ViewCounter(store);
        counter.Increment("a");

        await Assert.ThrowsAsync<TimeoutException>(async () => await counter.DisposeAsync());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Dispose_WaitsForBackgroundFlush_ThenFlushesRest()
    {
        var store = new FakeStore();
        var gate = Gate();
        store.Handler = n => n == 1 ? gate.Task : Task.CompletedTask;
        var counter = new ViewCounter(store, maxPendingKeys: 2);

        counter.Increment("a");
        counter.Increment("b");
        await TestWait.Until(() => store.Calls == 1);
        counter.Increment("c");

        var dispose = counter.DisposeAsync().AsTask();
        await Task.Delay(50);
        Assert.False(dispose.IsCompleted);

        gate.SetResult();
        await dispose;
        Assert.Equal(3, store.Totals.Count);
        Assert.Equal(1, store.MaxActive);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Stress_NoIncrementLost_EvenWithFailures()
    {
        var store = new FakeStore();
        var random = new ThreadLocal<Random>(() => new Random(Environment.CurrentManagedThreadId));
        store.Handler = n => n % 3 == 0 ? Task.FromException(new TimeoutException()) : Task.Run(() => { });
        var counter = new ViewCounter(store, maxPendingKeys: 5);
        using var stop = new CancellationTokenSource();

        var flusher = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                try { await counter.FlushAsync(); } catch (TimeoutException) { }
                await Task.Delay(1);
            }
        });

        await Task.WhenAll(Enumerable.Range(0, 8).Select(t => Task.Run(() =>
        {
            for (var i = 0; i < 2000; i++)
                counter.Increment("k" + random.Value!.Next(10));
        })));

        stop.Cancel();
        await flusher;

        store.Handler = null;
        await counter.DisposeAsync();

        Assert.Equal(16_000, store.Totals.Values.Sum());
    }
}

