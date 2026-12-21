using Tasks.Task70_ReadWriteLock;

namespace Tasks.Tests;

public class Task70_ReadMostlyStoreTests
{
    [Fact]
    public void SetGetRemoveCount()
    {
        using var store = new ReadMostlyStore<string, int>();

        store.Set("a", 1);
        store.Set("b", 2);
        store.Set("a", 10);

        Assert.Equal(2, store.Count);
        Assert.True(store.TryGet("a", out var a));
        Assert.Equal(10, a);
        Assert.False(store.TryGet("zzz", out _));

        Assert.True(store.Remove("a"));
        Assert.False(store.Remove("a"));
        Assert.Equal(1, store.Count);
    }

    [Fact]
    public void GetOrAdd_ReturnsExistingWithoutCallingFactory()
    {
        using var store = new ReadMostlyStore<string, int>();
        store.Set("k", 5);

        var value = store.GetOrAdd("k", _ => throw new InvalidOperationException("не должна вызываться"));

        Assert.Equal(5, value);
    }

    [Fact]
    public void GetOrAdd_CallsFactoryExactlyOnce_UnderContention()
    {
        using var store = new ReadMostlyStore<string, object>();
        var calls = 0;
        using var start = new ManualResetEventSlim(false);

        var tasks = Enumerable.Range(0, 16).Select(_ => Task.Factory.StartNew(() =>
        {
            start.Wait();
            return store.GetOrAdd("k", _ =>
            {
                Interlocked.Increment(ref calls);
                Thread.Sleep(50);
                return new object();
            });
        }, TaskCreationOptions.LongRunning)).ToArray();

        start.Set();
        Assert.True(Task.WaitAll(tasks, TimeSpan.FromSeconds(10)));

        Assert.Equal(1, calls);
        Assert.Single(tasks.Select(t => t.Result).Distinct());
    }

    [Fact]
    public void FactoryException_LeavesStoreUsable()
    {
        using var store = new ReadMostlyStore<string, int>();

        Assert.Throws<InvalidOperationException>(() => store.GetOrAdd("x", _ => throw new InvalidOperationException()));

        var work = Task.Run(() =>
        {
            store.Set("y", 1);
            return store.GetOrAdd("x", _ => 7);
        });

        Assert.True(work.Wait(TimeSpan.FromSeconds(5)), "хранилище осталось заблокированным");
        Assert.Equal(7, work.Result);
    }

    [Fact]
    public void Snapshot_IsIndependentCopy()
    {
        using var store = new ReadMostlyStore<string, int>();
        store.Set("a", 1);

        var snapshot = store.Snapshot();
        snapshot["b"] = 2;
        store.Set("c", 3);

        Assert.Equal(1, snapshot["a"]);
        Assert.False(snapshot.ContainsKey("c"));
        Assert.False(store.TryGet("b", out _));
    }

    [Fact]
    public void ConcurrentReadersAndWriters_ProduceConsistentResult()
    {
        using var store = new ReadMostlyStore<int, int>();
        const int writers = 4, perWriter = 1000;
        var stop = false;

        var readers = Enumerable.Range(0, 4).Select(_ => Task.Factory.StartNew(() =>
        {
            var rnd = new Random();
            while (!Volatile.Read(ref stop))
            {
                var key = rnd.Next(writers * perWriter);
                if (store.TryGet(key, out var v)) Assert.Equal(key * 2, v);
            }
        }, TaskCreationOptions.LongRunning)).ToArray();

        var writerTasks = Enumerable.Range(0, writers).Select(w => Task.Factory.StartNew(() =>
        {
            for (var i = 0; i < perWriter; i++)
            {
                var key = w * perWriter + i;
                store.Set(key, key * 2);
            }
        }, TaskCreationOptions.LongRunning)).ToArray();

        Assert.True(Task.WaitAll(writerTasks, TimeSpan.FromSeconds(20)));
        Volatile.Write(ref stop, true);
        Assert.True(Task.WaitAll(readers, TimeSpan.FromSeconds(20)));

        Assert.Equal(writers * perWriter, store.Count);
    }
}
