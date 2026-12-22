using Tasks.Task23_PeriodicWorker;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task23_PeriodicWorkerTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private readonly ManualDelay _delay = new();

    private PeriodicWorker Create(Func<CancellationToken, Task> work, Action<Exception>? onError = null) =>
        new(work, Interval, onError, _delay.Delay);

    [Fact]
    public void InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new PeriodicWorker(null!, Interval));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PeriodicWorker(_ => Task.CompletedTask, TimeSpan.Zero));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RunsImmediately_ThenAfterEachDelay()
    {
        var runs = 0;
        var worker = Create(_ => { Interlocked.Increment(ref runs); return Task.CompletedTask; });

        worker.Start();
        await TestWait.Until(() => _delay.Count == 1);
        Assert.Equal(1, runs);
        Assert.Equal(Interval, _delay.Duration(0));

        _delay.Fire(0);
        await TestWait.Until(() => _delay.Count == 2);
        Assert.Equal(2, runs);

        await worker.StopAsync().WaitAsync(Short);
        Assert.Equal(2, runs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DelayStarts_OnlyAfterWorkCompletes()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = Create(_ => gate.Task);

        worker.Start();
        await Task.Delay(50);
        Assert.Equal(0, _delay.Count);

        gate.SetResult();
        await TestWait.Until(() => _delay.Count == 1);
        await worker.StopAsync().WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Errors_DoNotStopTheLoop()
    {
        var errors = new List<Exception>();
        var runs = 0;
        var worker = Create(
            _ => ++runs == 1 ? throw new IOException() : Task.FromException(new TaskCanceledException()),
            errors.Add);

        worker.Start();
        await TestWait.Until(() => _delay.Count == 1);
        _delay.Fire(0);
        await TestWait.Until(() => _delay.Count == 2);
        await worker.StopAsync().WaitAsync(Short);

        Assert.Collection(errors,
            e => Assert.IsType<IOException>(e),
            e => Assert.IsType<TaskCanceledException>(e));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Stop_CancelsToken_AndWaitsForCurrentRun()
    {
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken seen = default;
        var started = false;
        var worker = Create(async ct =>
        {
            seen = ct;
            Volatile.Write(ref started, true);
            await finish.Task; // "доделываем" даже после отмены
        });

        worker.Start();
        await TestWait.Until(() => Volatile.Read(ref started));
        var stop = worker.StopAsync();

        Assert.True(seen.IsCancellationRequested);
        Assert.False(stop.IsCompleted);
        finish.SetResult();
        await stop.WaitAsync(Short);
        await worker.StopAsync().WaitAsync(Short);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task StartTwice_OrAfterStop_Throws()
    {
        var running = Create(_ => Task.CompletedTask);
        running.Start();
        Assert.Throws<InvalidOperationException>(running.Start);
        await running.StopAsync().WaitAsync(Short);

        var neverStarted = Create(_ => Task.CompletedTask);
        await neverStarted.StopAsync().WaitAsync(Short);
        Assert.Throws<InvalidOperationException>(neverStarted.Start);
    }
}
