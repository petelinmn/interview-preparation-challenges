using Tasks.Task92_AsyncDisposable;

namespace Tasks.Tests;

public class Task92_AsyncResourcesTests
{
    private static async IAsyncEnumerable<int> Source(List<string> log, int total)
    {
        log.Add("source started");
        try
        {
            for (var i = 1; i <= total; i++)
            {
                await Task.Yield();
                yield return i;
            }
        }
        finally
        {
            log.Add("source disposed");
        }
    }

    [Fact(Timeout = 10000)]
    public async Task Connection_WritesOpenFlushClose()
    {
        var log = new List<string>();

        await using (var connection = new AsyncConnection(log))
        {
            await connection.OpenAsync();
            Assert.Equal(["open"], log);
        }

        Assert.Equal(["open", "flush", "close"], log);
    }

    [Fact(Timeout = 10000)]
    public async Task Connection_DisposeAsync_IsIdempotent()
    {
        var log = new List<string>();
        var connection = new AsyncConnection(log);

        await connection.DisposeAsync();
        await connection.DisposeAsync();

        Assert.Equal(["flush", "close"], log);
    }

    [Fact(Timeout = 10000)]
    public async Task WithConnection_ReturnsResult_AndCloses()
    {
        var log = new List<string>();

        var result = await AsyncResources.WithConnectionAsync(log, async connection =>
        {
            await Task.Delay(5);
            log.Add("work");
            return 42;
        });

        Assert.Equal(42, result);
        Assert.Equal(["open", "work", "flush", "close"], log);
    }

    [Fact(Timeout = 10000)]
    public async Task WithConnection_ClosesEvenWhenWorkThrows()
    {
        var log = new List<string>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => AsyncResources.WithConnectionAsync<int>(log, async _ =>
        {
            await Task.Yield();
            throw new InvalidOperationException("boom");
        }));

        Assert.Equal(["open", "flush", "close"], log);
    }

    [Fact(Timeout = 10000)]
    public async Task SumFirst_StopsEarly_AndDisposesSource()
    {
        var log = new List<string>();

        var sum = await AsyncResources.SumFirstAsync(Source(log, 100), 3);

        Assert.Equal(6, sum);
        Assert.Equal(["source started", "source disposed"], log);
    }

    [Fact(Timeout = 10000)]
    public async Task SumFirst_FewerItemsThanCount_SumsAll()
    {
        var log = new List<string>();

        Assert.Equal(10, await AsyncResources.SumFirstAsync(Source(log, 4), 99));
        Assert.Equal("source disposed", log[^1]);
    }

    [Fact(Timeout = 10000)]
    public async Task SumFirst_NonPositiveCount_NeverStartsSource()
    {
        var log = new List<string>();

        Assert.Equal(0, await AsyncResources.SumFirstAsync(Source(log, 5), 0));
        Assert.Empty(log);
    }
}
