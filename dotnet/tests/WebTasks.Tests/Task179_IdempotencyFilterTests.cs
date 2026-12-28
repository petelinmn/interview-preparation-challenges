using Microsoft.AspNetCore.TestHost;
using WebTasks.Task179_Idempotency;

namespace WebTasks.Tests;

public class Task179_IdempotencyFilterTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Handler
    {
        public int Calls;
        public bool Fail;
        public readonly TaskCompletionSource Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static Task<WebApplication> Start(Handler handler) => TestApp.StartAsync(
        app => app.MapPost("/pay", async () =>
        {
            var call = Interlocked.Increment(ref handler.Calls);
            await handler.Gate.Task;
            if (handler.Fail) throw new InvalidOperationException();
            return Results.Created($"/pay/{call}", call);
        }).AddEndpointFilter<IdempotencyFilter>(),
        services => services.AddSingleton<IdempotencyStore>());

    private static Task<HttpResponseMessage> Pay(HttpClient client, string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/pay");
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        return client.SendAsync(request);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Без_ключа_400()
    {
        var handler = new Handler();
        await using var app = await Start(handler);

        Assert.Equal(HttpStatusCode.BadRequest, (await Pay(app.GetTestClient(), null)).StatusCode);
        Assert.Equal(0, handler.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Одновременные_и_повторные_запросы()
    {
        var handler = new Handler();
        await using var app = await Start(handler);
        var client = app.GetTestClient();

        var first = Pay(client, "k");
        var second = Pay(client, "k");
        await Task.Delay(50);
        handler.Gate.SetResult();
        HttpResponseMessage[] responses = [await first, await second, await Pay(client, "k")];

        foreach (var response in responses)
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.Equal("1", await response.Content.ReadAsStringAsync());
        }

        Assert.Equal(1, handler.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task После_ошибки_можно_повторить()
    {
        var handler = new Handler { Fail = true };
        handler.Gate.SetResult();
        await using var app = await Start(handler);
        var client = app.GetTestClient();
        await Assert.ThrowsAnyAsync<InvalidOperationException>(() => Pay(client, "k"));

        handler.Fail = false;

        Assert.Equal(HttpStatusCode.Created, (await Pay(client, "k")).StatusCode);
        Assert.Equal(2, handler.Calls);
    }
}
