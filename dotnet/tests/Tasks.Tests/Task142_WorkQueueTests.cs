using System.Collections.Concurrent;
using Tasks.InterviewTasks.Task142_WorkQueue;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task142_WorkQueueTests
{
    private static TaskCompletionSource NewGate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact]
    public void Constructor_Validates()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorkQueue<int>(0, 1, (_, _) => Task.CompletedTask));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorkQueue<int>(1, 0, (_, _) => Task.CompletedTask));
    }

    [Fact(Timeout = 10_000)]
    public async Task ProcessesEveryItemExactlyOnce()
    {
        var seen = new ConcurrentBag<int>();
        await using var queue = new WorkQueue<int>(4, 8, (item, _) =>
        {
            seen.Add(item);
            return Task.CompletedTask;
        });

        for (var i = 0; i < 500; i++)
            await queue.EnqueueAsync(i);
        await queue.CompleteAsync();

        Assert.Equal(Enumerable.Range(0, 500), seen.OrderBy(x => x));
        Assert.Equal(500, queue.Processed);
        Assert.Equal(0, queue.Failed);
    }

    [Fact(Timeout = 10_000)]
    public async Task RunsInParallel_ButNotMoreThanWorkerCount()
    {
        var running = 0;
        var maxRunning = 0;
        var gate = NewGate();
        await using var queue = new WorkQueue<int>(3, 20, async (_, _) =>
        {
            var now = Interlocked.Increment(ref running);
            int seenMax;
            while (now > (seenMax = Volatile.Read(ref maxRunning)))
                Interlocked.CompareExchange(ref maxRunning, now, seenMax);
            await gate.Task;
            Interlocked.Decrement(ref running);
        });

        for (var i = 0; i < 10; i++)
            await queue.EnqueueAsync(i);
        await TestWait.Until(() => Volatile.Read(ref running) == 3);
        await Task.Delay(100); // дать шанс лишним обработчикам
        Assert.Equal(3, Volatile.Read(ref running));

        gate.SetResult();
        await queue.CompleteAsync();

        Assert.Equal(3, maxRunning);
        Assert.Equal(10, queue.Processed);
    }

    [Fact(Timeout = 10_000)]
    public async Task FullQueue_BlocksProducer_UntilSpaceFrees()
    {
        var started = NewGate();
        var release = NewGate();
        await using var queue = new WorkQueue<int>(1, 1, async (item, _) =>
        {
            if (item == 1)
            {
                started.TrySetResult();
                await release.Task;
            }
        });

        await queue.EnqueueAsync(1);
        await started.Task;                      // единственный обработчик занят элементом 1
        await queue.EnqueueAsync(2);             // занял единственное место в очереди
        var third = queue.EnqueueAsync(3).AsTask();

        await Task.Delay(150);
        Assert.False(third.IsCompleted);          // очередь полна: отправитель ждёт

        release.SetResult();
        await third;
        await queue.CompleteAsync();
        Assert.Equal(3, queue.Processed);
    }

    [Fact(Timeout = 10_000)]
    public async Task CancelledEnqueue_Throws_AndItemIsNotQueued()
    {
        var started = NewGate();
        var release = NewGate();
        var handled = new ConcurrentBag<int>();
        await using var queue = new WorkQueue<int>(1, 1, async (item, _) =>
        {
            handled.Add(item);
            if (item == 1)
            {
                started.TrySetResult();
                await release.Task;
            }
        });
        await queue.EnqueueAsync(1);
        await started.Task;
        await queue.EnqueueAsync(2);

        using var cts = new CancellationTokenSource();
        var blocked = queue.EnqueueAsync(3, cts.Token).AsTask();
        await Task.Delay(50);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => blocked);

        release.SetResult();
        await queue.CompleteAsync();
        Assert.Equal([1, 2], handled.OrderBy(x => x));
    }

    [Fact(Timeout = 10_000)]
    public async Task HandlerException_DoesNotKillWorker()
    {
        var errors = new ConcurrentBag<(int Item, string Message)>();
        await using var queue = new WorkQueue<int>(
            1, 10,
            (item, _) => item % 2 == 0
                ? Task.FromException(new InvalidOperationException($"bad {item}"))
                : Task.CompletedTask,
            (item, ex) => errors.Add((item, ex.Message)));

        for (var i = 1; i <= 6; i++)
            await queue.EnqueueAsync(i);
        await queue.CompleteAsync();

        Assert.Equal(3, queue.Processed);
        Assert.Equal(3, queue.Failed);
        Assert.Equal([(2, "bad 2"), (4, "bad 4"), (6, "bad 6")], errors.OrderBy(e => e.Item));
    }

    [Fact(Timeout = 10_000)]
    public async Task SynchronousHandlerThrow_IsAlsoHandled()
    {
        await using var queue = new WorkQueue<int>(1, 10, (item, _) =>
        {
            if (item == 1) throw new InvalidOperationException("sync");
            return Task.CompletedTask;
        });

        await queue.EnqueueAsync(1);
        await queue.EnqueueAsync(2);
        await queue.CompleteAsync();

        Assert.Equal(1, queue.Failed);
        Assert.Equal(1, queue.Processed);
    }

    [Fact(Timeout = 10_000)]
    public async Task OnErrorThrowing_IsIgnored()
    {
        await using var queue = new WorkQueue<int>(
            1, 10,
            (item, _) => item == 1 ? Task.FromException(new InvalidOperationException()) : Task.CompletedTask,
            (_, _) => throw new InvalidOperationException("logger broke"));

        await queue.EnqueueAsync(1);
        await queue.EnqueueAsync(2);
        await queue.CompleteAsync();

        Assert.Equal(1, queue.Failed);
        Assert.Equal(1, queue.Processed);
    }

    [Fact(Timeout = 10_000)]
    public async Task Complete_DrainsEverythingAlreadyAccepted()
    {
        var gate = NewGate();
        var done = 0;
        await using var queue = new WorkQueue<int>(2, 50, async (_, _) =>
        {
            await gate.Task;
            Interlocked.Increment(ref done);
        });
        for (var i = 0; i < 30; i++)
            await queue.EnqueueAsync(i);

        var completing = queue.CompleteAsync();
        await Task.Delay(50);
        Assert.False(completing.IsCompleted);     // ждёт, пока обработают всё

        gate.SetResult();
        await completing;

        Assert.Equal(30, done);
        Assert.Equal(30, queue.Processed);
    }

    [Fact(Timeout = 10_000)]
    public async Task AfterComplete_EnqueueThrows_AndCompleteIsRepeatable()
    {
        await using var queue = new WorkQueue<int>(1, 1, (_, _) => Task.CompletedTask);
        await queue.CompleteAsync();

        await Assert.ThrowsAnyAsync<InvalidOperationException>(async () => await queue.EnqueueAsync(1));
        await queue.CompleteAsync();
    }

    [Fact(Timeout = 10_000)]
    public async Task Dispose_CancelsRunningHandlers_AndSkipsQueued()
    {
        var started = NewGate();
        var handled = 0;
        var queue = new WorkQueue<int>(1, 10, async (_, ct) =>
        {
            Interlocked.Increment(ref handled);
            started.TrySetResult();
            await Task.Delay(Timeout.Infinite, ct);
        });
        for (var i = 0; i < 5; i++)
            await queue.EnqueueAsync(i);
        await started.Task;

        await queue.DisposeAsync();

        Assert.Equal(1, handled);                  // остальные не запускались
        Assert.Equal(0, queue.Failed);             // отмена — не сбой обработчика
        await Assert.ThrowsAnyAsync<InvalidOperationException>(async () => await queue.EnqueueAsync(9));
        await queue.DisposeAsync();                // повторный вызов безопасен
    }
}
