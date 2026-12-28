using Tasks.CodeReview.Task161_ApiClient;

namespace Tasks.Tests;

public class Task161_ApiClientTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Transport(int status) : ITransport
    {
        public int Calls;

        public Task<int> SendAsync(Request request, CancellationToken cancellationToken)
        {
            Calls++;
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(status);
        }
    }

    private static readonly Request Get = new("GET", "/orders");

    private static (ApiClient Client, Transport Transport, List<TimeSpan> Delays) Create(int status)
    {
        var transport = new Transport(status);
        var delays = new List<TimeSpan>();
        var client = new ApiClient(transport, (duration, token) =>
        {
            delays.Add(duration);
            return Task.CompletedTask;
        });
        return (client, transport, delays);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Три_попытки_и_растущие_паузы()
    {
        var (client, transport, delays) = Create(503);

        Assert.Equal(503, await client.SendAsync(Get));

        Assert.Equal(3, transport.Calls);
        Assert.Equal([TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)], delays);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(201)]
    [InlineData(400)]
    [InlineData(404)]
    public async Task Постоянный_ответ_не_повторяется(int status)
    {
        var (client, transport, _) = Create(status);

        await client.SendAsync(Get);

        Assert.Equal(1, transport.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task POST_без_ключа_не_повторяется()
    {
        var (client, transport, _) = Create(503);

        await client.SendAsync(new Request("POST", "/orders"));

        Assert.Equal(1, transport.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Отмена_не_повторяется()
    {
        var (client, transport, _) = Create(200);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.SendAsync(Get, cts.Token));
        Assert.Equal(1, transport.Calls);
    }
}
