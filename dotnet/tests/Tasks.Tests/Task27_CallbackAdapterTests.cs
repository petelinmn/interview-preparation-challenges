using Tasks.Task27_CallbackToTask;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task27_CallbackAdapterTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    [Fact(Timeout = TimeoutMs)]
    public async Task NullArguments_Throw()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => CallbackAdapter.RequestAsync(null!, "q"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => CallbackAdapter.RequestAsync((_, _) => { }, null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Success_ReturnsResult_ExtraCallbacksIgnored()
    {
        var result = await CallbackAdapter.RequestAsync(
            (query, done) =>
            {
                done(query + "!", null);
                done("second", null);
                done(null, new IOException());
            },
            "hi");

        Assert.Equal("hi!", result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Errors_FaultTheTask()
    {
        await Assert.ThrowsAsync<IOException>(
            () => CallbackAdapter.RequestAsync((_, done) => done(null, new IOException()), "q"));
        await Assert.ThrowsAsync<FormatException>(
            () => CallbackAdapter.RequestAsync((_, _) => throw new FormatException(), "q"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_StopsWaiting_LateCallbackIsHarmless()
    {
        using var cts = new CancellationTokenSource();
        Action<string?, Exception?>? callback = null;
        var request = CallbackAdapter.RequestAsync((_, done) => callback = done, "q", cts.Token);

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request.WaitAsync(Short));
        callback!("late", null);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceledToken_DoesNotCallBegin()
    {
        var calls = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => CallbackAdapter.RequestAsync(
            (_, _) => calls++, "q", new CancellationToken(canceled: true)));

        Assert.Equal(0, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Continuation_DoesNotRunOnCallbackThread()
    {
        Action<string?, Exception?>? callback = null;
        var request = CallbackAdapter.RequestAsync((_, done) => callback = done, "q");
        Thread? libraryThread = null;
        var continuation = request.ContinueWith(
            _ => Thread.CurrentThread == libraryThread,
            TaskContinuationOptions.ExecuteSynchronously);

        var thread = new Thread(() => callback!("ok", null));
        libraryThread = thread;
        thread.Start();

        Assert.False(await continuation.WaitAsync(Short));
    }
}
