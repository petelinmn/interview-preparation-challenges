using Tasks.Task19_CircuitBreaker;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task19_CircuitBreakerTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);
    private readonly ManualTimeProvider _time = new();

    private CircuitBreaker Create(int threshold = 2) => new(threshold, Minute, _time);

    private static Task<int> Succeed(CircuitBreaker breaker) => breaker.ExecuteAsync(() => Task.FromResult(1));

    private static Task Fail(CircuitBreaker breaker) => Assert.ThrowsAsync<IOException>(
        () => breaker.ExecuteAsync<int>(() => throw new IOException()));

    private static TaskCompletionSource<int> Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CircuitBreaker(0, Minute, _time));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CircuitBreaker(1, TimeSpan.Zero, _time));
        Assert.Throws<ArgumentNullException>(() => new CircuitBreaker(1, Minute, null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Create().ExecuteAsync<int>(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConsecutiveFailures_Open_AndActionIsNotCalled()
    {
        var breaker = Create();
        var calls = 0;

        await Fail(breaker);
        Assert.Equal(CircuitState.Closed, breaker.State);
        await Fail(breaker);

        Assert.Equal(CircuitState.Open, breaker.State);
        await Assert.ThrowsAsync<CircuitOpenException>(() => breaker.ExecuteAsync(() => Task.FromResult(++calls)));
        Assert.Equal(0, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Success_ResetsFailureCount()
    {
        var breaker = Create();

        await Fail(breaker);
        await Succeed(breaker);
        await Fail(breaker);

        Assert.Equal(CircuitState.Closed, breaker.State);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AfterOpenDuration_SuccessfulProbe_Closes()
    {
        var breaker = Create();
        await Fail(breaker);
        await Fail(breaker);

        _time.Advance(Minute - TimeSpan.FromTicks(1));
        Assert.Equal(CircuitState.Open, breaker.State);
        _time.Advance(TimeSpan.FromTicks(1));
        Assert.Equal(CircuitState.HalfOpen, breaker.State);

        Assert.Equal(1, await Succeed(breaker));
        Assert.Equal(CircuitState.Closed, breaker.State);

        await Fail(breaker); // счётчик начат с нуля
        Assert.Equal(CircuitState.Closed, breaker.State);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedProbe_ReopensForFullDuration()
    {
        var breaker = Create();
        await Fail(breaker);
        await Fail(breaker);
        _time.Advance(Minute);

        await Fail(breaker);

        Assert.Equal(CircuitState.Open, breaker.State);
        _time.Advance(Minute / 2);
        await Assert.ThrowsAsync<CircuitOpenException>(() => Succeed(breaker));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task HalfOpen_AllowsOnlyOneProbe()
    {
        var breaker = Create(threshold: 1);
        await Fail(breaker);
        _time.Advance(Minute);
        var gate = Gate();

        var probe = breaker.ExecuteAsync(() => gate.Task);

        await Assert.ThrowsAsync<CircuitOpenException>(() => Succeed(breaker));
        gate.SetResult(5);
        Assert.Equal(5, await probe);
        Assert.Equal(CircuitState.Closed, breaker.State);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task StaleSuccess_DoesNotCloseCircuit()
    {
        var breaker = Create(threshold: 1);
        var gate = Gate();
        var old = breaker.ExecuteAsync(() => gate.Task);

        await Fail(breaker);
        gate.SetResult(1);
        await old;

        Assert.Equal(CircuitState.Open, breaker.State);
    }
}
