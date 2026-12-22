namespace Tasks.InterviewTasks.Task104_WebhookRetry.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 104. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Сколько попыток и сколько ждать максимум? Минуты или сутки?
//   • Что с вебхуком, от которого отказались: в «мёртвую» очередь,
//     показать магазину в кабинете?
//   • Важен ли порядок вебхуков для одного магазина?
//   • Повторы в этом же запросе или через очередь? (Здесь — в запросе;
//     для долгих повторов нужна очередь, иначе рестарт процесса их
//     потеряет.)
//
// Что повторять. 4xx — «ты прислал не то»: повтор даст тот же ответ.
// Исключения: 408 и 429 — «сейчас не могу, попробуй позже». 5xx и сетевые
// ошибки — проблемы сервера, они проходят.
//
// Экспоненциальная пауза. Если сервер упал под нагрузкой, фиксированные
// частые повторы от тысяч отправителей не дадут ему подняться.
// Удвоение паузы быстро снижает давление. Верхняя граница не даёт паузе
// вырасти до часов. Retry-After — прямая просьба сервера, её уважаем.
//
// Пауза через переданную функцию. Иначе тест на 5 попыток ждал бы
// 1+2+4+8 = 15 секунд. Это та же идея, что TimeProvider.
//
// Отмена не повторяется: фильтр when (!ct.IsCancellationRequested).
// Отмена во время паузы — delay сам бросит OperationCanceledException.
//
// Идемпотентность. Если магазин обработал вебхук, но ответ потерялся,
// повтор доставит его второй раз. Отправитель не может этого избежать:
// доставка «хотя бы один раз». Поэтому в вебхук кладут уникальный id
// события, и магазин игнорирует уже обработанные.
//
// Что обычно спрашивают дальше:
//   • Jitter: случайный разброс паузы, чтобы повторы не шли волной.
//   • Подпись вебхука (HMAC), чтобы магазин мог проверить отправителя.
//   • Circuit breaker на адрес магазина (задача 19).
// ============================================================================

public sealed record HttpResult(int StatusCode, TimeSpan? RetryAfter = null);

public interface IWebhookClient
{
    Task<HttpResult> Post(string url, string payload, CancellationToken cancellationToken);
}

public enum DeliveryOutcome
{
    Delivered,
    Rejected,
    GaveUp,
}

public sealed record WebhookDelivery(DeliveryOutcome Outcome, int Attempts, int? LastStatusCode);

public class WebhookSender
{
    public static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(30);

    private readonly IWebhookClient _client;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly int _maxAttempts;
    private readonly TimeSpan _baseDelay;

    public WebhookSender(
        IWebhookClient client,
        Func<TimeSpan, CancellationToken, Task>? delay = null,
        int maxAttempts = 5,
        TimeSpan? baseDelay = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        var @base = baseDelay ?? TimeSpan.FromSeconds(1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(@base, TimeSpan.Zero, nameof(baseDelay));

        _client = client;
        _delay = delay ?? ((duration, ct) => Task.Delay(duration, ct));
        _maxAttempts = maxAttempts;
        _baseDelay = @base;
    }

    public async Task<WebhookDelivery> SendAsync(string url, string payload, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        ArgumentException.ThrowIfNullOrEmpty(payload);

        int? lastStatus = null;
        for (var attempt = 1; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            TimeSpan? retryAfter = null;
            try
            {
                var response = await _client.Post(url, payload, cancellationToken);
                lastStatus = response.StatusCode;
                retryAfter = response.RetryAfter;

                if (response.StatusCode is >= 200 and < 300)
                    return new WebhookDelivery(DeliveryOutcome.Delivered, attempt, lastStatus);

                if (!IsRetryable(response.StatusCode))
                    return new WebhookDelivery(DeliveryOutcome.Rejected, attempt, lastStatus);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // Сетевая ошибка или таймаут — повторяем. В реальном коде — лог.
                lastStatus = null;
            }

            if (attempt == _maxAttempts)
                return new WebhookDelivery(DeliveryOutcome.GaveUp, attempt, lastStatus);

            await _delay(retryAfter ?? Backoff(attempt), cancellationToken);
        }
    }

    private static bool IsRetryable(int status) => status is >= 500 or 408 or 429;

    private TimeSpan Backoff(int failedAttempt)
    {
        // Ограничиваем степень, чтобы не переполнить ticks на больших номерах.
        var factor = Math.Pow(2, Math.Min(failedAttempt - 1, 30));
        var ticks = Math.Min(_baseDelay.Ticks * factor, MaxDelay.Ticks);
        return TimeSpan.FromTicks((long)ticks);
    }
}
