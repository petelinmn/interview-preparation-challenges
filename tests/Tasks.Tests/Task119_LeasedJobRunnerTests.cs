using Tasks.InterviewTasks.Task119_LeasedJob;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task119_LeasedJobRunnerTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);

    private sealed class FakeLeases : ILeaseStore
    {
        public readonly List<string> Log = new();
        public bool AcquireResult = true;
        public Queue<Func<Task<bool>>> RenewResults = new();
        public Exception? ReleaseError;
        public CancellationToken ReleaseToken = new(true);

        public Task<bool> TryAcquire(string name, string owner, TimeSpan ttl, CancellationToken cancellationToken)
        {
            lock (Log) Log.Add($"acquire {name} {owner} {ttl.TotalSeconds}");
            return Task.FromResult(AcquireResult);
        }

        public Task<bool> Renew(string name, string owner, TimeSpan ttl, CancellationToken cancellationToken)
        {
            lock (Log) Log.Add($"renew {name} {owner}");
            Func<Task<bool>>? next;
            lock (Log) RenewResults.TryDequeue(out next);
            return next?.Invoke() ?? Task.FromResult(true);
        }

        public Task Release(string name, string owner, CancellationToken cancellationToken)
        {
            lock (Log) Log.Add($"release {name} {owner}");
            ReleaseToken = cancellationToken;
            return ReleaseError is null ? Task.CompletedTask : Task.FromException(ReleaseError);
        }

        public int Count(string prefix)
        {
            lock (Log) return Log.Count(l => l.StartsWith(prefix));
        }
    }

    /// <summary>Работа, которой управляет тест.</summary>
    private sealed class ControlledJob
    {
        public readonly TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource Finish = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationToken Token;
        public bool ObserveToken = true;
        public volatile bool Ended;

        public async Task Run(CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            Started.SetResult();
            try
            {
                if (ObserveToken)
                    await Finish.Task.WaitAsync(cancellationToken);
                else
                    await Finish.Task;
            }
            finally
            {
                Ended = true;
            }
        }
    }

    private static (LeasedJobRunner Runner, FakeLeases Leases, ManualDelay Delay) Create()
    {
        var leases = new FakeLeases();
        var delay = new ManualDelay();
        return (new LeasedJobRunner(leases, "node-1", Ttl, delay.Delay), leases, delay);
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var leases = new FakeLeases();
        Assert.Throws<ArgumentNullException>(() => new LeasedJobRunner(null!, "n", Ttl));
        Assert.ThrowsAny<ArgumentException>(() => new LeasedJobRunner(leases, "", Ttl));
        Assert.ThrowsAny<ArgumentException>(() => new LeasedJobRunner(leases, null!, Ttl));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LeasedJobRunner(leases, "n", TimeSpan.Zero));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ValidatesArguments()
    {
        var (runner, _, _) = Create();
        await Assert.ThrowsAnyAsync<ArgumentException>(() => runner.RunAsync("", _ => Task.CompletedTask));
        await Assert.ThrowsAsync<ArgumentNullException>(() => runner.RunAsync("job", null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NotAcquired_JobNotRun()
    {
        var (runner, leases, _) = Create();
        leases.AcquireResult = false;
        var ran = false;

        var result = await runner.RunAsync("job", _ => { ran = true; return Task.CompletedTask; });

        Assert.Equal(JobRunResult.NotAcquired, result);
        Assert.False(ran);
        Assert.Equal(0, leases.Count("release"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task QuickJob_Completed_Released()
    {
        var (runner, leases, _) = Create();

        var result = await runner.RunAsync("job", _ => Task.CompletedTask);

        Assert.Equal(JobRunResult.Completed, result);
        Assert.Equal(["acquire job node-1 30", "release job node-1"], leases.Log);
        Assert.False(leases.ReleaseToken.CanBeCanceled);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RenewsEveryThirdOfTtl_WhileJobRuns()
    {
        var (runner, leases, delay) = Create();
        var job = new ControlledJob();

        var run = runner.RunAsync("job", job.Run);
        await job.Started.Task;

        for (var i = 0; i < 3; i++)
        {
            await TestWait.Until(() => delay.Count == i + 1);
            Assert.Equal(TimeSpan.FromSeconds(10), delay.Duration(i));
            delay.Fire(i);
            await TestWait.Until(() => leases.Count("renew") == i + 1);
        }

        job.Finish.SetResult();
        Assert.Equal(JobRunResult.Completed, await run);
        Assert.Equal(1, leases.Count("release"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task JobDone_RenewalStops()
    {
        var (runner, leases, delay) = Create();
        var job = new ControlledJob();

        var run = runner.RunAsync("job", job.Run);
        await job.Started.Task;
        await TestWait.Until(() => delay.Count == 1);

        job.Finish.SetResult();
        await run;

        delay.Fire(0); // Пауза уже отменена — продлевать нечего.
        await Task.Delay(50);
        Assert.Equal(0, leases.Count("renew"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RenewReturnsFalse_JobCancelled_LeaseLost_NoRelease()
    {
        var (runner, leases, delay) = Create();
        leases.RenewResults.Enqueue(() => Task.FromResult(false));
        var job = new ControlledJob();

        var run = runner.RunAsync("job", job.Run);
        await job.Started.Task;
        await TestWait.Until(() => delay.Count == 1);
        delay.Fire(0);

        Assert.Equal(JobRunResult.LeaseLost, await run);
        Assert.True(job.Token.IsCancellationRequested);
        Assert.True(job.Ended);
        Assert.Equal(0, leases.Count("release"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RenewThrows_TreatedAsLost()
    {
        var (runner, leases, delay) = Create();
        leases.RenewResults.Enqueue(() => Task.FromException<bool>(new TimeoutException("redis")));
        var job = new ControlledJob();

        var run = runner.RunAsync("job", job.Run);
        await job.Started.Task;
        await TestWait.Until(() => delay.Count == 1);
        delay.Fire(0);

        Assert.Equal(JobRunResult.LeaseLost, await run);
        Assert.Equal(0, leases.Count("release"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task LeaseLost_WaitsForJobThatIgnoresToken()
    {
        var (runner, leases, delay) = Create();
        leases.RenewResults.Enqueue(() => Task.FromResult(false));
        var job = new ControlledJob { ObserveToken = false };

        var run = runner.RunAsync("job", job.Run);
        await job.Started.Task;
        await TestWait.Until(() => delay.Count == 1);
        delay.Fire(0);

        await TestWait.Until(() => job.Token.IsCancellationRequested);
        await Task.Delay(50);
        Assert.False(run.IsCompleted);

        job.Finish.SetResult();
        Assert.Equal(JobRunResult.LeaseLost, await run);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task JobThrows_Released_ExceptionPropagates()
    {
        var (runner, leases, _) = Create();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runner.RunAsync("job", _ => Task.FromException(new InvalidOperationException("boom"))));

        Assert.Equal("boom", ex.Message);
        Assert.Equal(1, leases.Count("release"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task JobThrowsSynchronously_Released_ExceptionPropagates()
    {
        var (runner, leases, _) = Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runner.RunAsync("job", _ => throw new InvalidOperationException("sync")));

        Assert.Equal(1, leases.Count("release"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReleaseFailure_DoesNotChangeResult()
    {
        var (runner, leases, _) = Create();
        leases.ReleaseError = new TimeoutException("redis");

        Assert.Equal(JobRunResult.Completed, await runner.RunAsync("job", _ => Task.CompletedTask));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReleaseFailure_DoesNotHideJobError()
    {
        var (runner, leases, _) = Create();
        leases.ReleaseError = new TimeoutException("redis");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runner.RunAsync("job", _ => Task.FromException(new InvalidOperationException())));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancels_JobCancelled_Released_Throws()
    {
        var (runner, leases, _) = Create();
        var job = new ControlledJob();
        using var cts = new CancellationTokenSource();

        var run = runner.RunAsync("job", job.Run, cts.Token);
        await job.Started.Task;
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.True(job.Ended);
        Assert.Equal(1, leases.Count("release"));
        Assert.False(leases.ReleaseToken.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NothingRunsAfterReturn()
    {
        var (runner, leases, delay) = Create();
        var job = new ControlledJob();

        var run = runner.RunAsync("job", job.Run);
        await job.Started.Task;
        await TestWait.Until(() => delay.Count == 1);
        delay.Fire(0);
        await TestWait.Until(() => leases.Count("renew") == 1);
        await TestWait.Until(() => delay.Count == 2);

        job.Finish.SetResult();
        await run;

        var logSize = leases.Log.Count;
        delay.Fire(1);
        await Task.Delay(50);
        Assert.Equal(logSize, leases.Log.Count);
    }
}
