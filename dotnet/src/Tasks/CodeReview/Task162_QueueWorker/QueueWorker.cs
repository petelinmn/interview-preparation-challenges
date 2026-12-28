namespace Tasks.CodeReview.Task162_QueueWorker;

// ============================================================================
// Задача 162 (code review): обработчик очереди
// ============================================================================
//
// «Одно кривое сообщение остановило обработку на всю ночь, а после рестарта
// часть заказов пропала».
//
// Что должен делать класс:
//   • ProcessBatchAsync берёт сообщения из очереди, пока ReceiveAsync не
//     вернёт null.
//   • Ack — только после успешной обработки.
//   • Ошибка обработки: Nack (вернуть в очередь), а если Attempt >= MaxAttempts —
//     DeadLetter. Обработка остальных продолжается.
//   • Отмена прерывает работу; текущее сообщение не Ack и не DeadLetter.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task162_"
// ============================================================================

public sealed record Message(string Id, int Attempt = 1);

public interface IQueue
{
    Task<Message?> ReceiveAsync(CancellationToken cancellationToken);
    Task AckAsync(Message message);
    Task NackAsync(Message message);
    Task DeadLetterAsync(Message message);
}

public sealed class QueueWorker(IQueue queue, Func<Message, CancellationToken, Task> handler)
{
    public const int MaxAttempts = 3;

    public async Task ProcessBatchAsync(CancellationToken cancellationToken = default)
    {
        while (await queue.ReceiveAsync(cancellationToken) is { } message)
        {
            await queue.AckAsync(message);
            await handler(message, cancellationToken);
        }
    }
}
