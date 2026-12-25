using System.Net;
using System.Net.Http.Json;
using Shop.BuildingBlocks.Messaging;

namespace Shop.Payment.Features;

public sealed record ChargeResult(bool Approved, string? Reference, string? DeclineReason);

public sealed class PaymentGatewayUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

public interface IPaymentGateway
{
    /// <exception cref="PaymentGatewayUnavailableException">Шлюз не ответил (после повторов и защиты размыкателем).</exception>
    Task<ChargeResult> ChargeAsync(Guid orderId, long amountCents, CancellationToken ct);
}

/// <summary>
/// Клиент внешнего платёжного шлюза. Ключ идемпотентности = номер заказа: повтор запроса (в том числе автоматический
/// повтор resilience-конвейера после таймаута) не приведёт к двойному списанию.
/// </summary>
public sealed class HttpPaymentGateway(HttpClient http) : IPaymentGateway
{
    private sealed record ChargeRequest(Guid OrderId, long AmountCents);

    private sealed record ChargeResponse(string? TransactionId, string? Reason);

    public async Task<ChargeResult> ChargeAsync(Guid orderId, long amountCents, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/charge")
            {
                Content = JsonContent.Create(new ChargeRequest(orderId, amountCents)),
            };
            request.Headers.Add("Idempotency-Key", orderId.ToString());
            using var response = await http.SendAsync(request, ct);

            if (response.StatusCode == HttpStatusCode.PaymentRequired)
            {
                var body = await response.Content.ReadFromJsonAsync<ChargeResponse>(Json.Options, ct);
                return new ChargeResult(false, null, body?.Reason ?? "Платёж отклонён");
            }

            if (!response.IsSuccessStatusCode)
                throw new PaymentGatewayUnavailableException($"Платёжный шлюз недоступен (ответ {(int)response.StatusCode})");

            var ok = await response.Content.ReadFromJsonAsync<ChargeResponse>(Json.Options, ct);
            return new ChargeResult(true, ok?.TransactionId, null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or TimeoutException
                                      or Polly.CircuitBreaker.BrokenCircuitException or Polly.Timeout.TimeoutRejectedException)
        {
            if (ct.IsCancellationRequested)
                throw;
            throw new PaymentGatewayUnavailableException("Платёжный шлюз недоступен", e);
        }
    }
}
