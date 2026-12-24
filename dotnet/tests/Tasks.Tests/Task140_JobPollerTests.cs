using Tasks.InterviewTasks.Task140_JobPolling;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task140_JobPollerTests
{
    private sealed class ScriptedClient : IJobClient
    {
        private readonly Queue<object> _script;
        public int Calls;
        public CancellationToken LastToken;
        public string? LastJobId;

        public ScriptedClient(params object[] script) => _script = new Queue<object>(script);

        public Task<JobStatus> GetStatusAsync(string jobId, CancellationToken ct)
        {
            Calls++;
            LastToken = ct;
            LastJobId = jobId;
            var next = _script.Count > 0 ? _script.Dequeue() : new JobStatus(JobState.Running);
            return next switch
            {
                Exception ex => Task.FromException<JobStatus>(ex),
                JobStatus status => Task.FromResult(status),
                _ => throw new InvalidOperationException(),
            };
        }
    }

    private static readonly JobStatus Running = new(JobState.Running);
    private static readonly JobStatus Done = new(JobState.Succeeded, Result: "ok");
    private static Exception Boom => new HttpRequestException("network");

    private readonly ManualDelay _delay = new();

    private JobPoller Create(IJobClient client) => new(client, _delay.Delay);

    /// <summary>Ждёт появления i-й паузы, проверяет её длину и завершает.</summary>
    private async Task Step(int index, TimeSpan expected)
    {
        await TestWait.Until(() => _delay.Count > index, $"пауза №{index} не началась");
        Assert.Equal(expected, _delay.Duration(index));
        _delay.Fire(index);
    }

    private static TimeSpan S(int seconds) => TimeSpan.FromSeconds(seconds);

    [Fact(Timeout = 10_000)]
    public async Task EmptyJobId_Throws()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Create(new ScriptedClient()).WaitAsync(" "));
    }

    [Fact(Timeout = 10_000)]
    public async Task AlreadyDone_NoDelay()
    {
        var client = new ScriptedClient(Done);

        var result = await Create(client).WaitAsync("job-1");

        Assert.Equal(Done, result);
        Assert.Equal(0, _delay.Count);
        Assert.Equal("job-1", client.LastJobId);
    }

    [Fact(Timeout = 10_000)]
    public async Task Failed_IsAResult_NotAnException()
    {
        var failed = new JobStatus(JobState.Failed, Error: "bad input");

        var result = await Create(new ScriptedClient(failed)).WaitAsync("job");

        Assert.Equal(failed, result);
    }

    [Fact(Timeout = 10_000)]
    public async Task PollsWithGrowingPauses_UntilDone()
    {
        var client = new ScriptedClient(new JobStatus(JobState.Pending), Running, Running, Running, Running, Running, Done);

        var task = Create(client).WaitAsync("job");
        await Step(0, S(1));
        await Step(1, S(2));
        await Step(2, S(4));
        await Step(3, S(8));
        await Step(4, S(10));
        await Step(5, S(10));

        Assert.Equal(Done, await task);
        Assert.Equal(7, client.Calls);
        Assert.Equal(6, _delay.Count);
    }

    [Fact(Timeout = 10_000)]
    public async Task NoPauseAfterLastPoll_ThenTimeout()
    {
        var client = new ScriptedClient(); // всегда Running

        var task = Create(client).WaitAsync("job");
        for (var i = 0; i < JobPoller.MaxPolls - 1; i++)
            await Step(i, i switch { 0 => S(1), 1 => S(2), 2 => S(4), 3 => S(8), _ => S(10) });

        await Assert.ThrowsAsync<TimeoutException>(() => task);
        Assert.Equal(JobPoller.MaxPolls, client.Calls);
        Assert.Equal(JobPoller.MaxPolls - 1, _delay.Count);
    }

    [Fact(Timeout = 10_000)]
    public async Task TransientErrors_AreTolerated_AndCounterResets()
    {
        var client = new ScriptedClient(Boom, Boom, Boom, Running, Boom, Boom, Boom, Done);

        var task = Create(client).WaitAsync("job");
        for (var i = 0; i < 7; i++)
        {
            var index = i;
            await TestWait.Until(() => _delay.Count > index);
            _delay.Fire(index);
        }

        Assert.Equal(Done, await task);
        Assert.Equal(8, client.Calls);
    }

    [Fact(Timeout = 10_000)]
    public async Task TooManyConsecutiveErrors_ThrowsLastError()
    {
        var last = new HttpRequestException("final");
        var client = new ScriptedClient(Boom, Boom, Boom, last);

        var task = Create(client).WaitAsync("job");
        for (var i = 0; i < 3; i++)
        {
            var index = i;
            await TestWait.Until(() => _delay.Count > index);
            _delay.Fire(index);
        }

        var thrown = await Assert.ThrowsAsync<HttpRequestException>(() => task);
        Assert.Same(last, thrown);
        Assert.Equal(4, client.Calls);
        Assert.Equal(3, _delay.Count);
    }

    [Fact(Timeout = 10_000)]
    public async Task ErrorPolls_UseGrowingPauses()
    {
        var client = new ScriptedClient(Boom, Boom, Done);

        var task = Create(client).WaitAsync("job");
        await Step(0, S(1));
        await Step(1, S(2));

        Assert.Equal(Done, await task);
    }

    [Fact(Timeout = 10_000)]
    public async Task CancelDuringPause_Throws_NoMorePolls()
    {
        var client = new ScriptedClient();
        using var cts = new CancellationTokenSource();

        var task = Create(client).WaitAsync("job", cts.Token);
        await TestWait.Until(() => _delay.Count == 1);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Equal(1, client.Calls);
    }

    [Fact(Timeout = 10_000)]
    public async Task CancelledClientCall_IsNotTreatedAsTransientError()
    {
        using var cts = new CancellationTokenSource();
        var client = new CancellingClient(cts);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create(client).WaitAsync("job", cts.Token));

        Assert.Equal(1, client.Calls);
        Assert.Equal(0, _delay.Count);
    }

    [Fact(Timeout = 10_000)]
    public async Task TokenIsPassedToClient()
    {
        using var cts = new CancellationTokenSource();
        var client = new ScriptedClient(Done);

        await Create(client).WaitAsync("job", cts.Token);

        Assert.Equal(cts.Token, client.LastToken);
    }

    private sealed class CancellingClient(CancellationTokenSource cts) : IJobClient
    {
        public int Calls;

        public Task<JobStatus> GetStatusAsync(string jobId, CancellationToken ct)
        {
            Calls++;
            cts.Cancel();
            throw new OperationCanceledException(ct);
        }
    }
}
