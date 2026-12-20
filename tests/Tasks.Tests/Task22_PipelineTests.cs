using System.Collections.Concurrent;
using Tasks.Task22_Pipeline;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task22_PipelineTests
{
    private const int TimeoutMs = 15_000;
    private static readonly TimeSpan Short = TestWait.Short;

    private static Task<int> Same(int x, CancellationToken _) => Task.FromResult(x);
    private static Task Ignore(int x, CancellationToken _) => Task.CompletedTask;

    private static IEnumerable<int> Infinite()
    {
        for (var i = 0; ; i++)
            yield return i;
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidArguments_Throw()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => Pipeline.RunAsync<int, int>(null!, Same, Ignore, 1, 1));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Pipeline.RunAsync<int, int>([], null!, Ignore, 1, 1));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Pipeline.RunAsync<int, int>([], Same, null!, 1, 1));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Pipeline.RunAsync<int, int>([], Same, Ignore, 0, 1));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Pipeline.RunAsync<int, int>([], Same, Ignore, 1, 0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllItemsAreProcessed_ConsumerIsSequential()
    {
        var results = new List<int>();
        var inside = 0;
        var overlapped = false;

        await Pipeline.RunAsync<int, int>(
            Enumerable.Range(0, 500),
            async (x, _) => { await Task.Yield(); return x * 2; },
            async (x, _) =>
            {
                if (Interlocked.Increment(ref inside) != 1) overlapped = true;
                await Task.Yield();
                results.Add(x);
                Interlocked.Decrement(ref inside);
            },
            workers: 8, capacity: 4).WaitAsync(Short);

        Assert.False(overlapped);
        Assert.Equal(Enumerable.Range(0, 500).Select(x => x * 2), results.Order());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Transform_RunsInParallel()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var active = 0;

        var run = Pipeline.RunAsync<int, int>(
            Enumerable.Range(0, 10),
            async (x, _) => { Interlocked.Increment(ref active); await gate.Task; return x; },
            Ignore,
            workers: 3, capacity: 1);

        await TestWait.Until(() => Volatile.Read(ref active) == 3, "workers are not parallel");
        await Task.Delay(50);
        Assert.Equal(3, Volatile.Read(ref active));

        gate.SetResult();
        await run.WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SlowConsumer_LimitsReadAhead()
    {
        var pulled = 0;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        IEnumerable<int> Source()
        {
            for (var i = 0; i < 1_000; i++)
            {
                Interlocked.Increment(ref pulled);
                yield return i;
            }
        }

        var run = Pipeline.RunAsync<int, int>(Source(), Same, (_, _) => gate.Task, workers: 2, capacity: 5);
        await Task.Delay(200);

        Assert.InRange(Volatile.Read(ref pulled), 1, 2 * 5 + 2 + 2);
        gate.SetResult();
        await run.WaitAsync(Short);
        Assert.Equal(1_000, pulled);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task TransformError_StopsEverything()
    {
        var run = Pipeline.RunAsync<int, int>(
            Infinite(),
            (x, _) => x == 20 ? throw new FormatException() : Task.FromResult(x),
            Ignore,
            workers: 4, capacity: 2);

        await Assert.ThrowsAsync<FormatException>(() => run.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConsumerError_StopsEverything()
    {
        var run = Pipeline.RunAsync<int, int>(
            Infinite(), Same, (_, _) => throw new IOException(), workers: 4, capacity: 2);

        await Assert.ThrowsAsync<IOException>(() => run.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SourceError_IsPropagated()
    {
        IEnumerable<int> Broken()
        {
            yield return 1;
            throw new InvalidDataException();
        }

        var run = Pipeline.RunAsync<int, int>(Broken(), Same, Ignore, workers: 2, capacity: 2);

        await Assert.ThrowsAsync<InvalidDataException>(() => run.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_Stops()
    {
        using var cts = new CancellationTokenSource();
        var consumed = new ConcurrentQueue<int>();

        var run = Pipeline.RunAsync<int, int>(
            Infinite(), Same,
            (x, _) => { consumed.Enqueue(x); return Task.CompletedTask; },
            workers: 2, capacity: 2, cts.Token);
        await TestWait.Until(() => !consumed.IsEmpty);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Short));
    }
}
