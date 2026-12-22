using Tasks.InterviewTasks.Task104_WebhookRetry;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task104_WebhookSenderTests
{
    private const int TimeoutMs = 10_000;
    private const string Url = "https://shop.example/hook";

    private sealed class ScriptedClient(params Func<CancellationToken, Task<HttpResult>>[] script) : IWebhookClient
    {
        public int Calls;
        public CancellationToken LastToken;

        public Task<HttpResult> Post(string url, string payload, CancellationToken cancellationToken)
        {
            var i = Interlocked.Increment(ref Calls) - 1;
            LastToken = cancellationToken;
            return script[Math.Min(i, script.Length - 1)](cancellationToken);
        }
    }

    private static Func<CancellationToken, Task<HttpResult>> Status(int code, TimeSpan? retryAfter = null) =>
        _ => Task.FromResult(new HttpResult(code, retryAfter));

    private static Func<CancellationToken, Task<HttpResult>> Throws(Exception e) =>
        _ => Task.FromException<HttpResult>(e);

    private sealed class RecordingDelay
    {
        public List<TimeSpan> Delays { get; } = [];

        public Task Delay(TimeSpan duration, CancellationToken ct)
        {
            Delays.Add(duration);
            return Task.CompletedTask;
        }
    }

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var client = new ScriptedClient(Status(200));
        Assert.Throws<ArgumentNullException>(() => new WebhookSender(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WebhookSender(client, maxAttempts: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WebhookSender(client, baseDelay: TimeSpan.Zero));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyArguments_Throw()
    {
        var sender = new WebhookSender(new ScriptedClient(Status(200)));

        await Assert.ThrowsAnyAsync<ArgumentException>(() => sender.SendAsync("", "{}"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => sender.SendAsync(Url, ""));
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(200)]
    [InlineData(204)]
    public async Task Success_Delivered_FirstAttempt(int code)
    {
        var delay = new RecordingDelay();
        var result = await new WebhookSender(new ScriptedClient(Status(code)), delay.Delay).SendAsync(Url, "{}");

        Assert.Equal(new WebhookDelivery(DeliveryOutcome.Delivered, 1, code), result);
        Assert.Empty(delay.Delays);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(404)]
    [InlineData(410)]
    [InlineData(301)]
    public async Task NonRetryableCodes_RejectedImmediately(int code)
    {
        var client = new ScriptedClient(Status(code), Status(200));
        var delay = new RecordingDelay();

        var result = await new WebhookSender(client, delay.Delay).SendAsync(Url, "{}");

        Assert.Equal(new WebhookDelivery(DeliveryOutcome.Rejected, 1, code), result);
        Assert.Equal(1, client.Calls);
        Assert.Empty(delay.Delays);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(408)]
    [InlineData(429)]
    public async Task RetryableCodes_AreRetried(int code)
    {
        var client = new ScriptedClient(Status(code), Status(200));

        var result = await new WebhookSender(client, new RecordingDelay().Delay).SendAsync(Url, "{}");

        Assert.Equal(new WebhookDelivery(DeliveryOutcome.Delivered, 2, 200), result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Exceptions_AreRetried_SyncToo()
    {
        var client = new ScriptedClient(
            Throws(new HttpRequestException()),
            _ => throw new TimeoutException(),
            Status(200));

        var result = await new WebhookSender(client, new RecordingDelay().Delay).SendAsync(Url, "{}");

        Assert.Equal(new WebhookDelivery(DeliveryOutcome.Delivered, 3, 200), result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExponentialBackoff_CappedAtMax_NoDelayAfterLastAttempt()
    {
        var client = new ScriptedClient(Status(503));
        var delay = new RecordingDelay();

        var result = await new WebhookSender(client, delay.Delay, maxAttempts: 8, baseDelay: S(1)).SendAsync(Url, "{}");

        Assert.Equal(new WebhookDelivery(DeliveryOutcome.GaveUp, 8, 503), result);
        Assert.Equal([S(1), S(2), S(4), S(8), S(16), S(30), S(30)], delay.Delays);
        Assert.Equal(8, client.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RetryAfter_OverridesBackoff()
    {
        var client = new ScriptedClient(Status(429, S(7)), Status(503), Status(429, S(45)), Status(200));
        var delay = new RecordingDelay();

        await new WebhookSender(client, delay.Delay, baseDelay: S(1)).SendAsync(Url, "{}");

        Assert.Equal([S(7), S(2), S(45)], delay.Delays);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task GaveUp_AfterException_HasNullStatus()
    {
        var client = new ScriptedClient(Status(500), Throws(new HttpRequestException()));

        var result = await new WebhookSender(client, new RecordingDelay().Delay, maxAttempts: 2).SendAsync(Url, "{}");

        Assert.Equal(new WebhookDelivery(DeliveryOutcome.GaveUp, 2, null), result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SingleAttempt_NoDelay()
    {
        var delay = new RecordingDelay();

        var result = await new WebhookSender(new ScriptedClient(Status(500)), delay.Delay, maxAttempts: 1).SendAsync(Url, "{}");

        Assert.Equal(new WebhookDelivery(DeliveryOutcome.GaveUp, 1, 500), result);
        Assert.Empty(delay.Delays);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancellationDuringPause_StopsRetries()
    {
        var client = new ScriptedClient(Status(503));
        var delay = new ManualDelay();
        using var cts = new CancellationTokenSource();

        var run = new WebhookSender(client, delay.Delay).SendAsync(Url, "{}", cts.Token);
        await TestWait.Until(() => delay.Count == 1);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TestWait.Short));
        Assert.Equal(1, client.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancellationDuringRequest_IsNotRetried()
    {
        using var cts = new CancellationTokenSource();
        var client = new ScriptedClient(async ct =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return new HttpResult(200);
        });
        var delay = new RecordingDelay();

        var run = new WebhookSender(client, delay.Delay).SendAsync(Url, "{}", cts.Token);
        await TestWait.Until(() => Volatile.Read(ref client.Calls) == 1);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TestWait.Short));
        Assert.Equal(1, client.Calls);
        Assert.Empty(delay.Delays);
        Assert.Equal(cts.Token, client.LastToken);
    }
}
