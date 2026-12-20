using System.Collections.Concurrent;
using Tasks.Task21_Batcher;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task21_BatcherTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(1);

    private readonly ManualDelay _delay = new();
    private readonly ConcurrentQueue<int[]> _batches = new();

    private Task Record(IReadOnlyList<int> batch)
    {
        _batches.Enqueue([.. batch]);
        return Task.CompletedTask;
    }

    private Batcher<int> Create(int maxSize, Func<IReadOnlyList<int>, Task>? handler = null) =>
        new(maxSize, Window, handler ?? Record, _delay.Delay);

    [Fact]
    public void InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Batcher<int>(0, Window, Record));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Batcher<int>(1, TimeSpan.Zero, Record));
        Assert.Throws<ArgumentNullException>(() => new Batcher<int>(1, Window, null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FullBatch_IsSentWithoutWaitingForTimer()
    {
        var batcher = Create(maxSize: 3);

        await Task.WhenAll(batcher.AddAsync(1), batcher.AddAsync(2), batcher.AddAsync(3)).WaitAsync(Short);

        Assert.Equal([1, 2, 3], Assert.Single(_batches));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task PartialBatch_IsSentByTimer()
    {
        var batcher = Create(maxSize: 10);

        var first = batcher.AddAsync(1);
        var second = batcher.AddAsync(2);

        Assert.Equal(1, _delay.Count); // таймер один, заведён первым элементом
        Assert.Equal(Window, _delay.Duration(0));
        Assert.False(first.IsCompleted);
        _delay.Fire(0);
        await Task.WhenAll(first, second).WaitAsync(Short);

        Assert.Equal([1, 2], Assert.Single(_batches));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OldTimer_DoesNotFlushNextBatch()
    {
        var batcher = Create(maxSize: 2);
        await Task.WhenAll(batcher.AddAsync(1), batcher.AddAsync(2)).WaitAsync(Short);

        var third = batcher.AddAsync(3);
        _delay.Fire(0); // таймер уже отправленной пачки
        await Task.Delay(50);

        Assert.False(third.IsCompleted);
        _delay.Fire(1);
        await third.WaitAsync(Short);
        Assert.Equal(2, _batches.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task HandlerError_ReachesWholeBatch_NextBatchWorks()
    {
        var calls = 0;
        var batcher = Create(maxSize: 2, _ => ++calls == 1
            ? Task.FromException(new IOException())
            : Task.CompletedTask);

        var a = batcher.AddAsync(1);
        var b = batcher.AddAsync(2);

        await Assert.ThrowsAsync<IOException>(() => a.WaitAsync(Short));
        await Assert.ThrowsAsync<IOException>(() => b.WaitAsync(Short));
        await Task.WhenAll(batcher.AddAsync(3), batcher.AddAsync(4)).WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentAdds_EveryItemExactlyOnce()
    {
        const int items = 10_000;
        var batcher = new Batcher<int>(7, TimeSpan.FromMilliseconds(20), Record);

        await Task.WhenAll(Enumerable.Range(0, items).Select(i => Task.Run(() => batcher.AddAsync(i))))
            .WaitAsync(Short);

        Assert.All(_batches, batch => Assert.InRange(batch.Length, 1, 7));
        Assert.Equal(Enumerable.Range(0, items), _batches.SelectMany(b => b).Order());
    }
}
