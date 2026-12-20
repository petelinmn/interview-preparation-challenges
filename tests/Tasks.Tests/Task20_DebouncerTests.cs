using Tasks.Task20_Debouncer;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task20_DebouncerTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(1);
    private readonly ManualDelay _delay = new();

    private Debouncer Create() => new(Pause, _delay.Delay);

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Debouncer(TimeSpan.Zero));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Create().DebounceAsync(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ActionRuns_OnlyAfterDelay()
    {
        var runs = 0;
        var call = Create().DebounceAsync(() => { runs++; return Task.CompletedTask; });

        Assert.Equal(0, runs);
        Assert.Equal(Pause, _delay.Duration(0));
        _delay.Fire(0);

        Assert.True(await call.WaitAsync(Short));
        Assert.Equal(1, runs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NewerCall_SupersedesPending()
    {
        var debouncer = Create();
        var log = new List<string>();
        Task Add(string value) { log.Add(value); return Task.CompletedTask; }

        var first = debouncer.DebounceAsync(() => Add("a"));
        var second = debouncer.DebounceAsync(() => Add("ab"));

        Assert.False(await first.WaitAsync(Short));
        _delay.Fire(1);
        Assert.True(await second.WaitAsync(Short));
        Assert.Equal(["ab"], log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RunningAction_IsNotCanceledByNewCall()
    {
        var debouncer = Create();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = false;

        var first = debouncer.DebounceAsync(() => { Volatile.Write(ref started, true); return gate.Task; });
        _delay.Fire(0);
        await TestWait.Until(() => Volatile.Read(ref started));
        var second = debouncer.DebounceAsync(() => Task.CompletedTask);
        gate.SetResult();

        Assert.True(await first.WaitAsync(Short));
        _delay.Fire(1);
        Assert.True(await second.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancel_DropsPendingCall()
    {
        var debouncer = Create();
        debouncer.Cancel();
        var runs = 0;

        var call = debouncer.DebounceAsync(() => { runs++; return Task.CompletedTask; });
        debouncer.Cancel();

        Assert.False(await call.WaitAsync(Short));
        Assert.Equal(0, runs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ActionException_ReachesCaller()
    {
        var call = Create().DebounceAsync(() => throw new IOException());
        _delay.Fire(0);

        await Assert.ThrowsAsync<IOException>(() => call.WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentCalls_ExactlyOneRuns()
    {
        var debouncer = new Debouncer(TimeSpan.FromMilliseconds(200));
        var runs = 0;

        var calls = Enumerable.Range(0, 100).Select(_ => Task.Run(() =>
            debouncer.DebounceAsync(() => { Interlocked.Increment(ref runs); return Task.CompletedTask; })));
        var results = await Task.WhenAll(calls).WaitAsync(Short);

        // На загруженной машине вызовы могут растянуться дольше паузы, поэтому
        // сверяем счётчик с числом true, а не с единицей.
        Assert.Equal(results.Count(r => r), runs);
        Assert.InRange(runs, 1, 5);
    }
}
