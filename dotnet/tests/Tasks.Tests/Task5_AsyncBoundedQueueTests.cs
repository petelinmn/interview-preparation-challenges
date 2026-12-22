using System.Collections.Concurrent;
using Tasks.Task5_AsyncQueue;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task5_AsyncBoundedQueueTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    // Сколько ждать, чтобы убедиться, что задача НЕ завершилась
    private static Task NotTooLong() => Task.Delay(100);

    // ------------------------------------------------------------- аргументы

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Ctor_InvalidCapacity_Throws(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AsyncBoundedQueue<int>(capacity));
    }

    // --------------------------------------------------------------- базовое

    [Fact]
    public void NewQueue_IsEmpty()
    {
        var queue = new AsyncBoundedQueue<int>(3);

        Assert.Equal(0, queue.Count);
        Assert.False(queue.TryDequeue(out _));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Fifo_Order()
    {
        var queue = new AsyncBoundedQueue<int>(10);
        for (var i = 0; i < 10; i++)
            await queue.EnqueueAsync(i);

        Assert.Equal(10, queue.Count);
        for (var i = 0; i < 10; i++)
            Assert.Equal(i, await queue.DequeueAsync());
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void EnqueueAsync_WithFreeSpace_CompletesSynchronously()
    {
        var queue = new AsyncBoundedQueue<int>(2);

        Assert.True(queue.EnqueueAsync(1).IsCompletedSuccessfully);
        Assert.True(queue.EnqueueAsync(2).IsCompletedSuccessfully);
    }

    [Fact]
    public async Task DequeueAsync_WithItem_CompletesSynchronously()
    {
        var queue = new AsyncBoundedQueue<string>(2);
        queue.TryEnqueue("a");

        var task = queue.DequeueAsync();

        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal("a", await task);
    }

    [Fact]
    public void TryEnqueue_WhenFull_ReturnsFalse()
    {
        var queue = new AsyncBoundedQueue<int>(2);

        Assert.True(queue.TryEnqueue(1));
        Assert.True(queue.TryEnqueue(2));
        Assert.False(queue.TryEnqueue(3));
        Assert.Equal(2, queue.Count);

        Assert.True(queue.TryDequeue(out var first));
        Assert.Equal(1, first);
        Assert.True(queue.TryEnqueue(3));
    }

    [Fact]
    public void NullItems_AreSupported()
    {
        var queue = new AsyncBoundedQueue<string?>(2);

        Assert.True(queue.TryEnqueue(null));
        Assert.True(queue.TryDequeue(out var item));
        Assert.Null(item);
    }

    // ------------------------------------------------------------- ожидание

    [Fact(Timeout = TimeoutMs)]
    public async Task DequeueAsync_WaitsForItem()
    {
        var queue = new AsyncBoundedQueue<int>(1);

        var consumer = queue.DequeueAsync();
        await NotTooLong();
        Assert.False(consumer.IsCompleted);

        Assert.True(queue.TryEnqueue(42));

        Assert.Equal(42, await consumer.WaitAsync(Short));
        Assert.Equal(0, queue.Count); // элемент отдан ждущему, а не остался в очереди
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EnqueueAsync_WhenFull_WaitsForSpace()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        await queue.EnqueueAsync(1);

        var producer = queue.EnqueueAsync(2);
        await NotTooLong();
        Assert.False(producer.IsCompleted);
        Assert.Equal(1, queue.Count);

        Assert.Equal(1, await queue.DequeueAsync());
        await producer.WaitAsync(Short);

        Assert.Equal(1, queue.Count);
        Assert.Equal(2, await queue.DequeueAsync());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task WaitingProducers_AreServedInOrder()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        queue.TryEnqueue(0);

        var producers = Enumerable.Range(1, 5).Select(i => queue.EnqueueAsync(i)).ToArray();

        var received = new List<int>();
        for (var i = 0; i < 6; i++)
            received.Add(await queue.DequeueAsync().WaitAsync(Short));

        await Task.WhenAll(producers).WaitAsync(Short);
        Assert.Equal([0, 1, 2, 3, 4, 5], received);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task WaitingConsumers_AreServedInOrder()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        var consumers = Enumerable.Range(0, 5).Select(_ => queue.DequeueAsync()).ToArray();

        for (var i = 0; i < 5; i++)
            Assert.True(queue.TryEnqueue(i * 10));

        var results = await Task.WhenAll(consumers).WaitAsync(Short);
        Assert.Equal([0, 10, 20, 30, 40], results);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task TryDequeue_AlsoReleasesWaitingProducer()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        queue.TryEnqueue(1);
        var producer = queue.EnqueueAsync(2);

        Assert.True(queue.TryDequeue(out var item));
        Assert.Equal(1, item);

        await producer.WaitAsync(Short);
        Assert.True(queue.TryDequeue(out item));
        Assert.Equal(2, item);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Continuations_DoNotRunInline_InsideTryEnqueue()
    {
        // Консьюмер после получения элемента блокируется, пока продюсер не вернётся
        // из TryEnqueue. Если продолжение консьюмера выполняется синхронно внутри
        // TryEnqueue (TCS без RunContinuationsAsynchronously), TryEnqueue не вернётся никогда.
        var queue = new AsyncBoundedQueue<int>(1);
        using var producerReturned = new ManualResetEventSlim();

        var consumer = Task.Run(async () =>
        {
            var item = await queue.DequeueAsync();
            producerReturned.Wait(Short);
            return item;
        });
        await NotTooLong(); // консьюмер встал в ожидание

        var producer = Task.Run(() => queue.TryEnqueue(7));
        var finished = await Task.WhenAny(producer, Task.Delay(2_000));
        producerReturned.Set();

        Assert.Same(producer, finished);
        Assert.Equal(7, await consumer.WaitAsync(Short));
    }

    // ------------------------------------------------------------------ отмена

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceledToken_Throws_WithoutSideEffects()
    {
        var queue = new AsyncBoundedQueue<int>(2);
        var canceled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => queue.EnqueueAsync(1, canceled));
        Assert.Equal(0, queue.Count);

        queue.TryEnqueue(2);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => queue.DequeueAsync(canceled));
        Assert.Equal(1, queue.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CanceledWaitingConsumer_DoesNotSwallowItem()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        using var cts = new CancellationTokenSource();

        var canceledConsumer = queue.DequeueAsync(cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceledConsumer.WaitAsync(Short));

        Assert.True(queue.TryEnqueue(5));

        Assert.Equal(1, queue.Count);
        Assert.Equal(5, await queue.DequeueAsync().WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CanceledWaitingConsumer_InTheMiddle_IsSkipped()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        using var cts = new CancellationTokenSource();

        var first = queue.DequeueAsync();
        var canceled = queue.DequeueAsync(cts.Token);
        var third = queue.DequeueAsync();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled.WaitAsync(Short));

        queue.TryEnqueue(1);
        queue.TryEnqueue(2);

        Assert.Equal(1, await first.WaitAsync(Short));
        Assert.Equal(2, await third.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CanceledWaitingProducer_NeverAddsItem()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        queue.TryEnqueue(1);
        using var cts = new CancellationTokenSource();

        var canceledProducer = queue.EnqueueAsync(666, cts.Token);
        var normalProducer = queue.EnqueueAsync(2);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceledProducer.WaitAsync(Short));

        Assert.Equal(1, await queue.DequeueAsync());
        await normalProducer.WaitAsync(Short);
        Assert.Equal(2, await queue.DequeueAsync());

        Assert.Equal(0, queue.Count);
        Assert.False(queue.TryDequeue(out _));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancellationAfterCompletion_HasNoEffect()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        using var cts = new CancellationTokenSource();

        var consumer = queue.DequeueAsync(cts.Token);
        queue.TryEnqueue(3);
        Assert.Equal(3, await consumer.WaitAsync(Short));

        cts.Cancel(); // поздно — элемент уже получен

        Assert.Equal(0, queue.Count);
        Assert.True(queue.TryEnqueue(4));
        Assert.Equal(1, queue.Count);
    }

    // ------------------------------------------------------------- Complete

    [Fact(Timeout = TimeoutMs)]
    public async Task Complete_RejectsNewItems()
    {
        var queue = new AsyncBoundedQueue<int>(2);
        queue.Complete();

        await Assert.ThrowsAsync<InvalidOperationException>(() => queue.EnqueueAsync(1));
        Assert.False(queue.TryEnqueue(1));
        Assert.Equal(0, queue.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Complete_AllowsDrainingRemainingItems_ThenThrows()
    {
        var queue = new AsyncBoundedQueue<int>(3);
        queue.TryEnqueue(1);
        queue.TryEnqueue(2);
        queue.Complete();

        Assert.Equal(1, await queue.DequeueAsync());
        Assert.True(queue.TryDequeue(out var second));
        Assert.Equal(2, second);

        await Assert.ThrowsAsync<InvalidOperationException>(() => queue.DequeueAsync());
        Assert.False(queue.TryDequeue(out _));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Complete_WakesWaitingConsumers()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        var consumers = Enumerable.Range(0, 3).Select(_ => queue.DequeueAsync()).ToArray();

        queue.Complete();

        foreach (var consumer in consumers)
            await Assert.ThrowsAsync<InvalidOperationException>(() => consumer.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Complete_FailsWaitingProducers_AndDropsTheirItems()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        queue.TryEnqueue(1);
        var producer = queue.EnqueueAsync(2);

        queue.Complete();

        await Assert.ThrowsAsync<InvalidOperationException>(() => producer.WaitAsync(Short));
        Assert.Equal(1, await queue.DequeueAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => queue.DequeueAsync());
    }

    [Fact]
    public void Complete_IsIdempotent()
    {
        var queue = new AsyncBoundedQueue<int>(1);
        queue.TryEnqueue(1);

        queue.Complete();
        queue.Complete();

        Assert.True(queue.TryDequeue(out var item));
        Assert.Equal(1, item);
    }

    // ---------------------------------------------------------------- стресс

    [Fact(Timeout = 20_000)]
    public async Task Stress_ManyProducersAndConsumers_EachItemDeliveredExactlyOnce()
    {
        const int producers = 8;
        const int consumers = 8;
        const int perProducer = 5_000;
        var queue = new AsyncBoundedQueue<int>(16);
        var received = new ConcurrentBag<int>();
        var currentMax = 0;

        var producerTasks = Enumerable.Range(0, producers).Select(p => Task.Run(async () =>
        {
            for (var i = 0; i < perProducer; i++)
            {
                await queue.EnqueueAsync(p * perProducer + i);
                var count = queue.Count;
                if (count > Volatile.Read(ref currentMax))
                    Interlocked.Exchange(ref currentMax, count);
            }
        })).ToArray();

        var consumerTasks = Enumerable.Range(0, consumers).Select(c => Task.Run(async () =>
        {
            var rnd = new Random(c);
            while (true)
            {
                try
                {
                    // Часть ожиданий отменяется — элементы при этом не должны теряться
                    using var cts = new CancellationTokenSource();
                    if (rnd.Next(4) == 0)
                        cts.CancelAfter(rnd.Next(0, 2));
                    received.Add(await queue.DequeueAsync(cts.Token));
                }
                catch (OperationCanceledException)
                {
                }
                catch (InvalidOperationException)
                {
                    return; // очередь завершена и пуста
                }
            }
        })).ToArray();

        await Task.WhenAll(producerTasks).WaitAsync(TimeSpan.FromSeconds(15));
        queue.Complete();
        await Task.WhenAll(consumerTasks).WaitAsync(TimeSpan.FromSeconds(15));

        var all = received.Order().ToArray();
        Assert.Equal(producers * perProducer, all.Length);
        Assert.Equal(Enumerable.Range(0, producers * perProducer), all);
        Assert.InRange(currentMax, 0, 16);
    }

    [Fact(Timeout = 20_000)]
    public async Task Stress_CanceledProducers_ItemsAddedOnlyIfEnqueueSucceeded()
    {
        var queue = new AsyncBoundedQueue<int>(4);
        var succeeded = new ConcurrentBag<int>();
        var received = new ConcurrentBag<int>();
        var producersDone = 0;
        const int producerCount = 4;

        var producers = Enumerable.Range(0, producerCount).Select(p => Task.Run(async () =>
        {
            var rnd = new Random(p);
            for (var i = 0; i < 3_000; i++)
            {
                var item = p * 10_000 + i;
                using var cts = new CancellationTokenSource();
                if (rnd.Next(3) == 0)
                    cts.CancelAfter(rnd.Next(0, 2));
                try
                {
                    await queue.EnqueueAsync(item, cts.Token);
                    succeeded.Add(item);
                }
                catch (OperationCanceledException)
                {
                }
            }
            Interlocked.Increment(ref producersDone);
        })).ToArray();

        var consumer = Task.Run(async () =>
        {
            while (Volatile.Read(ref producersDone) < producerCount || queue.Count > 0)
            {
                if (queue.TryDequeue(out var item))
                    received.Add(item);
                else
                    await Task.Yield();
            }
        });

        await Task.WhenAll(producers).WaitAsync(TimeSpan.FromSeconds(15));
        await consumer.WaitAsync(TimeSpan.FromSeconds(15));
        while (queue.TryDequeue(out var rest))
            received.Add(rest);

        Assert.Equal(succeeded.Order(), received.Order());
    }
}
