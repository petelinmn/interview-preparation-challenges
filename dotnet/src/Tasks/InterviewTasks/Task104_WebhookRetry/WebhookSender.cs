namespace Tasks.InterviewTasks.Task104_WebhookRetry;

// ============================================================================
// Задача 104: отправка вебхука с повторами
// ============================================================================
//
// Контекст. Платёжный сервис уведомляет магазины о событиях вебхуками:
// POST на адрес магазина. Серверы магазинов бывают перегружены, лежат или
// отвечают ошибками. Повторять нужно с умом: не долбить упавший сервер
// и не повторять то, что повторять бессмысленно.
//
// Требования:
//   1. Ответ 2xx -> Delivered.
//   2. Повторяются: 5xx, 408 (Request Timeout), 429 (Too Many Requests)
//      и любое исключение клиента, кроме отмены.
//      Остальные коды (4xx, 1xx, 3xx) -> Rejected сразу, без повторов.
//   3. Всего не больше maxAttempts попыток. Последняя неудача -> GaveUp.
//      LastStatusCode — код последнего ответа или null, если последняя
//      попытка закончилась исключением. Attempts — сколько было попыток.
//   4. Пауза перед повтором: baseDelay * 2^(k-1), где k — номер упавшей
//      попытки (1 с, 2 с, 4 с, ... при baseDelay = 1 с), но не больше
//      MaxDelay. Если в ответе есть RetryAfter — пауза ровно RetryAfter.
//      После последней попытки паузы нет.
//   5. Паузы делаются только через переданную функцию delay (по умолчанию
//      Task.Delay) — так их можно проверить в тестах.
//   6. cancellationToken передаётся и в клиент, и в delay. Отмена ->
//      OperationCanceledException, новых попыток нет.
//   7. url или payload пустые -> ArgumentException. client == null ->
//      ArgumentNullException. maxAttempts < 1 или baseDelay <= 0 ->
//      ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Сколько ждать максимум? Что
//     делать с вебхуком, от которого отказались? Порядок вебхуков важен?)
//   • Почему 400 повторять бессмысленно, а 429 — нужно?
//   • Зачем экспоненциальная пауза, а не фиксированная?
//   • Магазин получил вебхук, но ответ потерялся по таймауту. Что будет
//     при повторе и как магазину с этим жить?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task104"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Цикл for по попыткам. Внутри: отправить, классифицировать ответ,
//      решить — вернуть результат или подождать.
//   2. Отдельный метод «нужно ли повторять этот код».
//   3. TimeSpan.FromTicks(Math.Min(...)) или сравнение TimeSpan.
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

    public WebhookSender(
        IWebhookClient client,
        Func<TimeSpan, CancellationToken, Task>? delay = null,
        int maxAttempts = 5,
        TimeSpan? baseDelay = null)
    {
        throw new NotImplementedException();
    }

    public Task<WebhookDelivery> SendAsync(string url, string payload, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
