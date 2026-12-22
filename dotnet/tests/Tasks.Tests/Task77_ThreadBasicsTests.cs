using System.Collections.Concurrent;
using Tasks.Task77_Threads;

namespace Tasks.Tests;

public class Task77_ThreadBasicsTests
{
    [Fact]
    public void RunWorkers_ResultsAreInIndexOrder()
    {
        var results = ThreadBasics.RunWorkers(5, i => i * i);

        Assert.Equal([0, 1, 4, 9, 16], results);
    }

    [Fact]
    public void RunWorkers_EachWorkerSeesItsOwnIndex_OnSeparateThreads()
    {
        var seen = new ConcurrentBag<int>();
        var threadIds = new ConcurrentBag<int>();

        ThreadBasics.RunWorkers(8, i =>
        {
            Thread.Sleep(30); // даём циклу дойти до конца, пока потоки ещё работают
            seen.Add(i);
            threadIds.Add(Environment.CurrentManagedThreadId);
            return i;
        });

        Assert.Equal(Enumerable.Range(0, 8), seen.OrderBy(x => x));
        Assert.Equal(8, threadIds.Distinct().Count());
    }

    [Fact]
    public void RunWorkers_InvalidCount_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ThreadBasics.RunWorkers(0, i => i));

    [Fact]
    public void StartBackground_IsBackgroundNamedAndRunning()
    {
        using var release = new ManualResetEventSlim(false);
        using var ran = new ManualResetEventSlim(false);

        var thread = ThreadBasics.StartBackground("worker-1", () =>
        {
            ran.Set();
            release.Wait();
        });

        try
        {
            Assert.True(thread.IsBackground);
            Assert.Equal("worker-1", thread.Name);
            Assert.True(ran.Wait(TimeSpan.FromSeconds(5)));
            Assert.True(thread.IsAlive);
        }
        finally
        {
            release.Set();
            thread.Join();
        }
    }

    [Fact]
    public void RunCatching_ReturnsNullOnSuccess()
    {
        var ran = false;

        Assert.Null(ThreadBasics.RunCatching(() => ran = true));
        Assert.True(ran);
    }

    [Fact]
    public void RunCatching_ReturnsExceptionInsteadOfCrashing()
    {
        var ex = ThreadBasics.RunCatching(() => throw new InvalidOperationException("boom"));

        Assert.IsType<InvalidOperationException>(ex);
        Assert.Equal("boom", ex!.Message);
    }

    [Fact]
    public void RunCatching_RunsOnAnotherThread()
    {
        var callerThread = Environment.CurrentManagedThreadId;
        var workerThread = -1;

        ThreadBasics.RunCatching(() => workerThread = Environment.CurrentManagedThreadId);

        Assert.NotEqual(callerThread, workerThread);
    }
}
