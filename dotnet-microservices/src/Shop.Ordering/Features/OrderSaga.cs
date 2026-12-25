using Microsoft.EntityFrameworkCore;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;
using Shop.Ordering.Data;
using Shop.Ordering.Domain;

namespace Shop.Ordering.Features;

/// <summary>
/// Применяет событие саги к заказу: блокирует строку заказа, выполняет переход автомата и записывает ответные сообщения
/// и событие Kafka в ту же транзакцию. Обработка идемпотентна (inbox) и сериализована по заказу (FOR UPDATE).
/// </summary>
public sealed class OrderSaga(OrderingDb db, ILogger<OrderSaga> log)
{
    public async Task RunAsync(Guid messageId, string consumer, Guid orderId, Func<Order, IReadOnlyList<Message>> apply,
        CancellationToken ct)
    {
        var done = await Inbox.RunOnceAsync(db, messageId, consumer, async () =>
        {
            var order = await LockAsync(orderId, ct);
            if (order is null)
            {
                log.LogWarning("{Consumer}: заказ {OrderId} не найден, сообщение пропущено", consumer, orderId);
                return;
            }

            ApplyTo(order, apply(order));
        }, ct);

        if (!done)
            log.LogInformation("{Consumer} {MessageId} уже обработан, пропуск", consumer, messageId);
    }

    /// <summary>Читает заказ с блокировкой строки (до конца транзакции другие обработчики того же заказа ждут).</summary>
    public async Task<Order?> LockAsync(Guid orderId, CancellationToken ct)
    {
        var order = await db.Orders.FromSqlInterpolated($"""SELECT * FROM orders WHERE "Id" = {orderId} FOR UPDATE""")
            .FirstOrDefaultAsync(ct);
        if (order is not null)
            await db.Entry(order).Collection(o => o.Items).LoadAsync(ct);
        return order;
    }

    /// <summary>Ставит в outbox ответные сообщения и, если статус изменился, событие в Kafka. Вызывается внутри транзакции.</summary>
    public void ApplyTo(Order order, IReadOnlyList<Message> outgoing)
    {
        foreach (var m in outgoing)
            db.EnqueueRabbit(m);
        var before = db.Entry(order).Property(o => o.Version).OriginalValue;
        if (order.Version != before)
            db.EnqueueKafka(Topics.OrderEvents, order.Id.ToString(), order.ToStatusEvent());
    }
}

public sealed class StockReservedHandler(OrderSaga saga, TimeProvider time) : IMessageHandler<StockReserved>
{
    public Task HandleAsync(StockReserved m, CancellationToken ct) =>
        saga.RunAsync(m.MessageId, nameof(StockReserved), m.OrderId, o => o.OnStockReserved(time.GetUtcNow()), ct);
}

public sealed class StockRejectedHandler(OrderSaga saga, TimeProvider time) : IMessageHandler<StockRejected>
{
    public Task HandleAsync(StockRejected m, CancellationToken ct) =>
        saga.RunAsync(m.MessageId, nameof(StockRejected), m.OrderId, o => o.OnStockRejected(m.Reason, time.GetUtcNow()), ct);
}

public sealed class PaymentSucceededHandler(OrderSaga saga, TimeProvider time) : IMessageHandler<PaymentSucceeded>
{
    public Task HandleAsync(PaymentSucceeded m, CancellationToken ct) =>
        saga.RunAsync(m.MessageId, nameof(PaymentSucceeded), m.OrderId, o => o.OnPaymentSucceeded(time.GetUtcNow()), ct);
}

public sealed class PaymentFailedHandler(OrderSaga saga, TimeProvider time) : IMessageHandler<PaymentFailed>
{
    public Task HandleAsync(PaymentFailed m, CancellationToken ct) =>
        saga.RunAsync(m.MessageId, nameof(PaymentFailed), m.OrderId, o => o.OnPaymentFailed(m.Reason, time.GetUtcNow()), ct);
}
