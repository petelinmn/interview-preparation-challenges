using Microsoft.Extensions.Http.Resilience;

namespace Shop.Payment.Features;

public static class GatewayRegistration
{
    /// <summary>
    /// Клиент шлюза с защитой: таймаут одной попытки, повторы с нарастающей паузой и размыкатель цепи.
    /// Размыкатель после серии неудач на время перестаёт обращаться к шлюзу, чтобы не добивать его и не копить ожидающие запросы.
    /// </summary>
    public static IHttpClientBuilder AddPaymentGateway(this IServiceCollection services, IConfiguration cfg)
    {
        var r = cfg.GetSection("Gateway");
        var client = services.AddHttpClient<IPaymentGateway, HttpPaymentGateway>(c =>
            c.BaseAddress = new Uri(r["Url"] ?? "http://localhost:5008"));
        client.AddStandardResilienceHandler(o =>
            {
                o.AttemptTimeout.Timeout = TimeSpan.FromMilliseconds(r.GetValue("AttemptTimeoutMs", 1500));
                o.Retry.MaxRetryAttempts = r.GetValue("MaxRetries", 2);
                o.Retry.Delay = TimeSpan.FromMilliseconds(r.GetValue("RetryDelayMs", 200));
                o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(r.GetValue("BreakerSamplingSeconds", 10));
                o.CircuitBreaker.MinimumThroughput = r.GetValue("BreakerMinThroughput", 10);
                o.CircuitBreaker.FailureRatio = r.GetValue("BreakerFailureRatio", 0.5);
                o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(r.GetValue("BreakerBreakSeconds", 5));
                o.TotalRequestTimeout.Timeout = TimeSpan.FromMilliseconds(r.GetValue("TotalTimeoutMs", 8000));
            });
        return client;
    }
}
