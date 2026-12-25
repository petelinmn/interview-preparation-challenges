namespace Shop.Contracts.Messages;

/// <summary>Базовый тип любого сообщения. MessageId нужен для идемпотентности потребителей.</summary>
public abstract record Message
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
}

public sealed record OrderLine(Guid ProductId, int Quantity, long UnitPriceCents);

// ---- RabbitMQ: команды и ответы саги -------------------------------------------------

/// <summary>Ordering -> Catalog: зарезервировать остатки под заказ.</summary>
public sealed record ReserveStock(Guid OrderId, IReadOnlyList<OrderLine> Items) : Message;

/// <summary>Catalog -> Ordering: резерв выполнен.</summary>
public sealed record StockReserved(Guid OrderId) : Message;

/// <summary>Catalog -> Ordering: резерв невозможен (не хватает товара или товара нет).</summary>
public sealed record StockRejected(Guid OrderId, string Reason) : Message;

/// <summary>Ordering -> Catalog: компенсация, снять резерв.</summary>
public sealed record ReleaseStock(Guid OrderId) : Message;

/// <summary>Ordering -> Payment: списать деньги.</summary>
public sealed record ChargePayment(Guid OrderId, long AmountCents) : Message;

/// <summary>Ordering -> Payment: вернуть деньги за заказ, закрывшийся раньше, чем пришла оплата.</summary>
public sealed record RefundPayment(Guid OrderId) : Message;

public sealed record PaymentSucceeded(Guid OrderId) : Message;

public sealed record PaymentFailed(Guid OrderId, string Reason) : Message;

/// <summary>Ordering -> Catalog и Notification: заказ подтверждён (Catalog списывает резерв окончательно).</summary>
public sealed record OrderConfirmed(Guid OrderId, Guid UserId, long TotalCents) : Message;

/// <summary>Ordering -> Notification: заказ не удался.</summary>
public sealed record OrderFailed(Guid OrderId, Guid UserId, string Reason) : Message;

// ---- Kafka: события-факты ---------------------------------------------------------------

/// <summary>Catalog -> Kafka (ключ productId): товар создан или изменён. Version растёт при каждом изменении.</summary>
public sealed record ProductChanged(
    Guid ProductId, string Sku, string Name, string Description, long PriceCents, int Available, long Version) : Message;

/// <summary>Ordering -> Kafka (ключ orderId): статус заказа изменился.</summary>
public sealed record OrderStatusChanged(
    Guid OrderId, Guid UserId, string Status, long TotalCents, IReadOnlyList<OrderLine> Items, long Version) : Message;

public static class Topics
{
    public const string ProductEvents = "product-events";
    public const string OrderEvents = "order-events";
}
