using Tasks.Task13_RequestCounter;

namespace Tasks.Tests;

public class Task13_RequestCounterTests
{
    private const int TimeoutMs = 15_000;
    private static readonly int ThreadCount = Math.Max(4, Environment.ProcessorCount * 2);

    // --------------------------------------------------------------- базовое

    [Fact]
    public void Null_Throws()
    {
        var counter = new RequestCounter();

        Assert.Throws<ArgumentNullException>(() => counter.Increment(null!));
        Assert.Throws<ArgumentNullException>(() => counter.Get(null!));
    }

    [Fact]
    public void NewCounter_IsEmpty()
    {
        var counter = new RequestCounter();

        Assert.Equal(0, counter.Total);
        Assert.Equal(0, counter.Get("/api/users"));
        Assert.Empty(counter.Snapshot());
    }

    [Fact]
    public void Increment_CountsPerEndpoint()
    {
        var counter = new RequestCounter();

        counter.Increment("/api/users");
        counter.Increment("/api/users");
        counter.Increment("/api/orders");

        Assert.Equal(2, counter.Get("/api/users"));
        Assert.Equal(1, counter.Get("/api/orders"));
        Assert.Equal(0, counter.Get("/api/other"));
        Assert.Equal(3, counter.Total);
    }

    [Fact]
    public void Get_UnknownEndpoint_DoesNotCreateIt()
    {
        var counter = new RequestCounter();

        counter.Get("/never-called");

        Assert.Empty(counter.Snapshot());
    }

    [Fact]
    public void Endpoints_AreCaseInsensitive()
    {
        var counter = new RequestCounter();

        counter.Increment("/api/Users");
        counter.Increment("/API/users");
        counter.Increment("/api/users");

        Assert.Equal(3, counter.Get("/Api/Users"));
        Assert.Single(counter.Snapshot());
    }

    [Fact]
    public void EmptyEndpoint_IsJustAnotherKey()
    {
        var counter = new RequestCounter();

        counter.Increment("");

        Assert.Equal(1, counter.Get(""));
    }

    // ------------------------------------------------------------- Snapshot

    [Fact]
    public void Snapshot_ContainsAllCounters()
    {
        var counter = new RequestCounter();
        counter.Increment("/a");
        counter.Increment("/b");
        counter.Increment("/b");

        var snapshot = counter.Snapshot();

        Assert.Equal(2, snapshot.Count);
        Assert.Equal(1, snapshot["/a"]);
        Assert.Equal(2, snapshot["/b"]);
    }

    [Fact]
    public void Snapshot_IsACopy()
    {
        var counter = new RequestCounter();
        counter.Increment("/a");

        var snapshot = counter.Snapshot();
        counter.Increment("/a");
        counter.Increment("/b");

        Assert.Equal(1, snapshot["/a"]);
        Assert.False(snapshot.ContainsKey("/b"));
        Assert.Equal(2, counter.Get("/a"));
    }

    [Fact]
    public void Snapshot_IsCaseInsensitiveToo()
    {
        var counter = new RequestCounter();
        counter.Increment("/api/users");

        Assert.Equal(1, counter.Snapshot()["/API/USERS"]);
    }

    // ------------------------------------------------------- потокобезопасность

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentIncrements_SameEndpoint_NoLostUpdates()
    {
        const int perThread = 100_000;
        var counter = new RequestCounter();

        await RunConcurrently(ThreadCount, _ =>
        {
            for (var i = 0; i < perThread; i++)
                counter.Increment("/hot");
        });

        Assert.Equal((long)ThreadCount * perThread, counter.Get("/hot"));
        Assert.Equal((long)ThreadCount * perThread, counter.Total);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentIncrements_NewEndpointsAppearingConcurrently()
    {
        // Все потоки одновременно создают одни и те же новые ключи —
        // гонка "кто первым добавит эндпоинт в словарь".
        const int endpoints = 1_000;
        var counter = new RequestCounter();

        await RunConcurrently(ThreadCount, _ =>
        {
            for (var i = 0; i < endpoints; i++)
                counter.Increment($"/e/{i}");
        });

        var snapshot = counter.Snapshot();
        Assert.Equal(endpoints, snapshot.Count);
        Assert.All(snapshot.Values, v => Assert.Equal(ThreadCount, v));
        Assert.Equal((long)endpoints * ThreadCount, counter.Total);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReadsDuringWrites_DoNotThrow_AndNeverGoBackwards()
    {
        var counter = new RequestCounter();
        var stop = false;
        var readerFailed = false;

        var reader = Task.Factory.StartNew(() =>
        {
            long last = 0;
            while (!Volatile.Read(ref stop))
            {
                var snapshot = counter.Snapshot(); // обход словаря во время записи не должен падать
                var current = counter.Get("/x");
                if (current < last)
                    readerFailed = true;
                last = current;
                _ = snapshot.Count;
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        await RunConcurrently(ThreadCount, worker =>
        {
            for (var i = 0; i < 50_000; i++)
            {
                counter.Increment("/x");
                counter.Increment($"/w{worker}/{i % 100}");
            }
        });

        Volatile.Write(ref stop, true);
        await reader;

        Assert.False(readerFailed, "counter value went backwards");
        Assert.Equal(ThreadCount * 50_000L, counter.Get("/x"));
    }

    // ---------------------------------------------------------------- helpers

    // LongRunning — отдельные потоки; Barrier — чтобы все стартовали одновременно.
    private static Task RunConcurrently(int threads, Action<int> body)
    {
        var barrier = new Barrier(threads);
        var tasks = Enumerable.Range(0, threads).Select(worker => Task.Factory.StartNew(() =>
        {
            barrier.SignalAndWait();
            body(worker);
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default));

        return Task.WhenAll(tasks).ContinueWith(t =>
        {
            barrier.Dispose();
            t.GetAwaiter().GetResult();
        }, TaskScheduler.Default);
    }
}
