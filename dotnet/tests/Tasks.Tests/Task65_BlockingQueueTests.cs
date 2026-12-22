using System.Collections.Concurrent;
using Tasks.Task65_Monitor;

namespace Tasks.Tests;

public class Task65_BlockingQueueTests
{
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(5);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidCapacity_Throws(int capacity) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new BlockingQueue<int>(capacity));

    [Fact]
    public void IsFifo()
    {
        var queue = new BlockingQueue<int>(5);
        queue.Put(1);
        queue.Put(2);
        queue.Put(3);

        Assert.Equal(3, queue.Count);
        Assert.Equal([1, 2, 3], [queue.Take(), queue.Take(), queue.Take()]);
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void Take_BlocksUntilItemArrives()
    {
        var queue = new BlockingQueue<int>(2);
        var taker = Task.Factory.StartNew(() => queue.Take(), TaskCreationOptions.LongRunning);

        Assert.False(taker.Wait(150));
        queue.Put(42);

        Assert.True(taker.Wait(Long));
        Assert.Equal(42, taker.Result);
    }

    [Fact]
    public void Put_BlocksWhileFull()
    {
        var queue = new BlockingQueue<int>(1);
        queue.Put(1);
        var putter = Task.Factory.StartNew(() => queue.Put(2), TaskCreationOptions.LongRunning);

        Assert.False(putter.Wait(150));
        Assert.Equal(1, queue.Take());

        Assert.True(putter.Wait(Long));
        Assert.Equal(2, queue.Take());
    }

    [Fact]
    public void TryTake_TimesOutOnEmptyQueue()
    {
        var queue = new BlockingQueue<string>(1);

        var ok = queue.TryTake(TimeSpan.FromMilliseconds(100), out var item);

        Assert.False(ok);
        Assert.Null(item);
    }

    [Fact]
    public void TryTake_ReturnsItemThatArrivesInTime()
    {
        var queue = new BlockingQueue<string>(1);
        _ = Task.Run(async () =>
        {
            await Task.Delay(100);
            queue.Put("late");
        });

        var ok = queue.TryTake(Long, out var item);

        Assert.True(ok);
        Assert.Equal("late", item);
    }

    [Fact]
    public void ManyProducersAndConsumers_NoLossNoDuplicates()
    {
        const int producers = 4, consumers = 4, perProducer = 500;
        var queue = new BlockingQueue<int>(3);
        var received = new ConcurrentBag<int>();
        var tasks = new List<Task>();

        for (var p = 0; p < producers; p++)
        {
            var start = p * perProducer;
            tasks.Add(Task.Factory.StartNew(() =>
            {
                for (var i = 0; i < perProducer; i++) queue.Put(start + i);
            }, TaskCreationOptions.LongRunning));
        }

        for (var c = 0; c < consumers; c++)
        {
            tasks.Add(Task.Factory.StartNew(() =>
            {
                for (var i = 0; i < producers * perProducer / consumers; i++) received.Add(queue.Take());
            }, TaskCreationOptions.LongRunning));
        }

        Assert.True(Task.WaitAll(tasks.ToArray(), TimeSpan.FromSeconds(20)));
        Assert.Equal(Enumerable.Range(0, producers * perProducer), received.OrderBy(x => x));
        Assert.Equal(0, queue.Count);
    }
}
