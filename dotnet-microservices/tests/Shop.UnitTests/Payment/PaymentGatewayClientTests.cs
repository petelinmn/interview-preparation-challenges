using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Payment.Features;

namespace Shop.UnitTests.Payment;

/// <summary>Клиент шлюза вместе с настоящим resilience-конвейером, но против управляемого «сервера» (без сети).</summary>
public class PaymentGatewayClientTests
{
    private sealed class Scripted(Func<HttpRequestMessage, int, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        public int Calls;
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var n = Interlocked.Increment(ref Calls);
            lock (Requests) Requests.Add(request);
            return await respond(request, n, ct);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode code, string json) =>
        new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static (IPaymentGateway Gateway, Scripted Handler) Build(Func<HttpRequestMessage, int, CancellationToken, Task<HttpResponseMessage>> respond,
        int minThroughput = 1000)
    {
        var handler = new Scripted(respond);
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Gateway:Url"] = "http://gateway",
            ["Gateway:AttemptTimeoutMs"] = "200",
            ["Gateway:MaxRetries"] = "2",
            ["Gateway:RetryDelayMs"] = "10",
            ["Gateway:BreakerSamplingSeconds"] = "10",
            ["Gateway:BreakerMinThroughput"] = minThroughput.ToString(),
            ["Gateway:BreakerBreakSeconds"] = "30",
            ["Gateway:TotalTimeoutMs"] = "5000",
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPaymentGateway(cfg).ConfigurePrimaryHttpMessageHandler(() => handler);
        return (services.BuildServiceProvider().GetRequiredService<IPaymentGateway>(), handler);
    }

    [Fact]
    public async Task Approved_ReturnsReference_AndSendsIdempotencyKey()
    {
        var orderId = Guid.NewGuid();
        var (gw, handler) = Build((_, _, _) => Task.FromResult(Json(HttpStatusCode.OK, "{\"transactionId\":\"tx-1\"}")));

        var result = await gw.ChargeAsync(orderId, 2550, CancellationToken.None);

        Assert.True(result.Approved);
        Assert.Equal("tx-1", result.Reference);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(orderId.ToString(), request.Headers.GetValues("Idempotency-Key").Single());
        Assert.Equal("/charge", request.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task Declined_IsAnAnswer_NotRetried()
    {
        var (gw, handler) = Build((_, _, _) => Task.FromResult(Json(HttpStatusCode.PaymentRequired, "{\"reason\":\"Недостаточно средств\"}")));

        var result = await gw.ChargeAsync(Guid.NewGuid(), 666, CancellationToken.None);

        Assert.False(result.Approved);
        Assert.Equal("Недостаточно средств", result.DeclineReason);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task TransientFailure_IsRetried_UntilSuccess()
    {
        var (gw, handler) = Build((_, n, _) => Task.FromResult(n < 2
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : Json(HttpStatusCode.OK, "{\"transactionId\":\"tx-2\"}")));

        var result = await gw.ChargeAsync(Guid.NewGuid(), 100, CancellationToken.None);

        Assert.True(result.Approved);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task PersistentFailure_GivesUp_AfterRetries_AsUnavailable()
    {
        var (gw, handler) = Build((_, _, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));

        await Assert.ThrowsAsync<PaymentGatewayUnavailableException>(() => gw.ChargeAsync(Guid.NewGuid(), 100, CancellationToken.None));

        Assert.Equal(3, handler.Calls);   // первая попытка + 2 повтора
    }

    [Fact]
    public async Task SlowGateway_TimesOutPerAttempt_ThenUnavailable()
    {
        var (gw, handler) = Build(async (_, _, ct) =>
        {
            await Task.Delay(2000, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var sw = System.Diagnostics.Stopwatch.StartNew();
        await Assert.ThrowsAsync<PaymentGatewayUnavailableException>(() => gw.ChargeAsync(Guid.NewGuid(), 100, CancellationToken.None));

        Assert.Equal(3, handler.Calls);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(3), $"таймаут попытки не сработал: {sw.Elapsed}");
    }

    [Fact]
    public async Task CircuitBreaker_Opens_AndStopsCallingGateway()
    {
        var (gw, handler) = Build((_, _, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)), minThroughput: 5);

        for (var i = 0; i < 3; i++)
            await Assert.ThrowsAsync<PaymentGatewayUnavailableException>(() => gw.ChargeAsync(Guid.NewGuid(), 100, CancellationToken.None));
        var callsWhenOpen = handler.Calls;
        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<PaymentGatewayUnavailableException>(() => gw.ChargeAsync(Guid.NewGuid(), 100, CancellationToken.None));

        Assert.True(callsWhenOpen < 9, "размыкатель не сработал за три заказа");
        Assert.Equal(callsWhenOpen, handler.Calls);   // шлюз больше не вызывается, пока цепь разомкнута
    }

    [Fact]
    public async Task CallerCancellation_IsNotReportedAsGatewayOutage()
    {
        var (gw, _) = Build(async (_, _, ct) =>
        {
            await Task.Delay(5000, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var cts = new CancellationTokenSource(50);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => gw.ChargeAsync(Guid.NewGuid(), 100, cts.Token));
    }
}
