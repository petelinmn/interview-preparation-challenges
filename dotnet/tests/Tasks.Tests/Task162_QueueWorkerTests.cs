using Tasks.CodeReview.Task162_QueueWorker;

namespace Tasks.Tests;

public class Task162_QueueWorkerTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Queue(params Message[] messages) : IQueue
    {
        private readonly Queue<Message> _items = new(messages);
        public readonly List<string> Log = [];

        public Task<Message?> ReceiveAsync(CancellationToken cancellationToken) =>
            Task.FromResult(_items.TryDequeue(out var message) ? message : null);

        public Task AckAsync(Message message) => Add("ack", message);
        public Task NackAsync(Message message) => Add("nack", message);
        public Task DeadLetterAsync(Message message) => Add("dead", message);

        private Task Add(string action, Message message)
        {
            Log.Add($"{action}:{message.Id}");
            return Task.CompletedTask;
        }
    }

    private static Task Handle(Message message, CancellationToken cancellationToken) =>
        message.Id.StartsWith("bad") ? throw new InvalidOperationException() : Task.CompletedTask;

    [Fact(Timeout = TimeoutMs)]
    public async Task Ошибка_не_останавливает_обработку()
    {
        var queue = new Queue(new("bad"), new("ok"));

        await new QueueWorker(queue, Handle).ProcessBatchAsync();

        Assert.Equal(["nack:bad", "ack:ok"], queue.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task После_лимита_попыток_dead_letter()
    {
        var queue = new Queue(new Message("bad", QueueWorker.MaxAttempts));

        await new QueueWorker(queue, Handle).ProcessBatchAsync();

        Assert.Equal(["dead:bad"], queue.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Отмена_не_подтверждает_сообщение()
    {
        var queue = new Queue(new Message("ok"));
        using var cts = new CancellationTokenSource();
        var worker = new QueueWorker(queue, (_, token) =>
        {
            cts.Cancel();
            token.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => worker.ProcessBatchAsync(cts.Token));
        Assert.Empty(queue.Log);
    }
}
