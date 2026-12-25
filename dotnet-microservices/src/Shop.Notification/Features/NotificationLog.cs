using Shop.BuildingBlocks.Messaging;
using Shop.BuildingBlocks.Security;
using Shop.Contracts.Messages;

namespace Shop.Notification.Features;

public sealed record SentNotification(Guid MessageId, Guid UserId, Guid OrderId, string Subject, string Body, DateTimeOffset SentAt);

/// <summary>
/// Имитация отправки письма: пишем в лог и храним последние записи в памяти. Повторные сообщения (тот же MessageId)
/// игнорируются, чтобы клиент не получил два письма. В боевой системе список обработанных хранят в базе.
/// </summary>
public sealed class NotificationLog(TimeProvider time, ILogger<NotificationLog> log)
{
    public const int Capacity = 1000;
    private readonly object _gate = new();
    private readonly Queue<SentNotification> _items = new();
    private readonly HashSet<Guid> _seen = [];

    public bool Send(Guid messageId, Guid userId, Guid orderId, string subject, string body)
    {
        lock (_gate)
        {
            if (!_seen.Add(messageId))
                return false;
            _items.Enqueue(new SentNotification(messageId, userId, orderId, subject, body, time.GetUtcNow()));
            while (_items.Count > Capacity)
                _seen.Remove(_items.Dequeue().MessageId);
        }

        log.LogInformation("Письмо пользователю {UserId}: {Subject}", userId, subject);
        return true;
    }

    public IReadOnlyList<SentNotification> ForUser(Guid userId)
    {
        lock (_gate)
            return _items.Where(n => n.UserId == userId).ToList();
    }
}

public sealed class OrderConfirmedHandler(NotificationLog log) : IMessageHandler<OrderConfirmed>
{
    public Task HandleAsync(OrderConfirmed m, CancellationToken ct)
    {
        log.Send(m.MessageId, m.UserId, m.OrderId, "Заказ подтверждён", $"Заказ {m.OrderId} на сумму {m.TotalCents / 100m:F2} подтверждён.");
        return Task.CompletedTask;
    }
}

public sealed class OrderFailedHandler(NotificationLog log) : IMessageHandler<OrderFailed>
{
    public Task HandleAsync(OrderFailed m, CancellationToken ct)
    {
        log.Send(m.MessageId, m.UserId, m.OrderId, "Заказ не оформлен", $"Заказ {m.OrderId} не оформлен: {m.Reason}.");
        return Task.CompletedTask;
    }
}
