using System.Collections.Concurrent;
using Tasks.Task18_PingPong;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task18_PingPongTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PingPong(-1));
        await Assert.ThrowsAsync<ArgumentNullException>(() => new PingPong(1).PingAsync(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => new PingPong(1).PongAsync(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ZeroRounds_CompletesWithoutPrinting()
    {
        var game = new PingPong(0);
        var printed = 0;

        await game.PongAsync(() => printed++).WaitAsync(Short);
        await game.PingAsync(() => printed++).WaitAsync(Short);

        Assert.Equal(0, printed);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Output_StrictlyAlternates(bool pongStartsFirst)
    {
        const int rounds = 1_000;
        var game = new PingPong(rounds);
        var log = new ConcurrentQueue<string>();
        Task Ping() => Task.Run(() => game.PingAsync(() => log.Enqueue("ping")));
        Task Pong() => Task.Run(() => game.PongAsync(() => log.Enqueue("pong")));

        var first = pongStartsFirst ? Pong() : Ping();
        await Task.Delay(20);
        var second = pongStartsFirst ? Ping() : Pong();
        await Task.WhenAll(first, second).WaitAsync(Short);

        var expected = Enumerable.Range(0, rounds * 2).Select(i => i % 2 == 0 ? "ping" : "pong");
        Assert.Equal(expected, log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task WaitingPong_IsAsynchronous_AndCancelable()
    {
        using var cts = new CancellationTokenSource();

        var pong = new PingPong(1).PongAsync(() => { }, cts.Token);
        Assert.False(pong.IsCompleted);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pong.WaitAsync(Short));
    }
}
