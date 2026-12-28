namespace Tasks.CodeReview.Task162_QueueWorker.Solution;

// Замечания к исходному коду:
//   1. Ack до обработки — это at-most-once: при сбое сообщение потеряно.
//   2. Исключение обработчика останавливает весь цикл.
//   3. Нет предела попыток и dead letter: «ядовитое» сообщение вечно.
//   Следствие at-least-once: обработчик обязан быть идемпотентным.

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
            try
            {
                await handler(message, cancellationToken);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                if (message.Attempt >= MaxAttempts)
                    await queue.DeadLetterAsync(message);
                else
                    await queue.NackAsync(message);
                continue;
            }

            await queue.AckAsync(message);
        }
    }
}
