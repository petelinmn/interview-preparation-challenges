using Tasks.Task73_Lazy;

namespace Tasks.Tests;

public class Task73_LazyInitTests
{
    private static T[] ReadConcurrently<T>(Lazy<T> lazy, int threads)
    {
        using var start = new ManualResetEventSlim(false);
        var tasks = Enumerable.Range(0, threads)
            .Select(_ => Task.Factory.StartNew(() =>
            {
                start.Wait();
                return lazy.Value;
            }, TaskCreationOptions.LongRunning))
            .ToArray();

        start.Set();
        Assert.True(Task.WaitAll(tasks, TimeSpan.FromSeconds(20)));
        return tasks.Select(t => t.Result).ToArray();
    }

    [Fact]
    public void BothAreLazy()
    {
        var calls = 0;

        var cached = LazyInit.CreateCached(() => ++calls);
        var retrying = LazyInit.CreateRetrying(() => ++calls);

        Assert.False(cached.IsValueCreated);
        Assert.False(retrying.IsValueCreated);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Cached_RunsFactoryOnceUnderRace()
    {
        var calls = 0;
        var lazy = LazyInit.CreateCached(() =>
        {
            Interlocked.Increment(ref calls);
            Thread.Sleep(80);
            return new object();
        });

        var values = ReadConcurrently(lazy, 16);

        Assert.Equal(1, calls);
        Assert.Single(values.Distinct());
    }

    [Fact]
    public void Cached_CachesException()
    {
        var calls = 0;
        var lazy = LazyInit.CreateCached<int>(() =>
        {
            calls++;
            throw new InvalidOperationException("сбой");
        });

        var first = Assert.Throws<InvalidOperationException>(() => lazy.Value);
        var second = Assert.Throws<InvalidOperationException>(() => lazy.Value);

        Assert.Same(first, second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void Retrying_DoesNotCacheException()
    {
        var calls = 0;
        var lazy = LazyInit.CreateRetrying(() =>
        {
            if (++calls == 1) throw new InvalidOperationException("временный сбой");
            return 42;
        });

        Assert.Throws<InvalidOperationException>(() => lazy.Value);

        Assert.Equal(42, lazy.Value);
        Assert.Equal(2, calls);
        Assert.Equal(42, lazy.Value);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Retrying_AllThreadsSeeTheSamePublishedValue()
    {
        var lazy = LazyInit.CreateRetrying(() =>
        {
            Thread.Sleep(50);
            return new object();
        });

        var values = ReadConcurrently(lazy, 16);

        Assert.Single(values.Distinct());
    }
}
