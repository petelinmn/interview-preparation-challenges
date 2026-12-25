using Shop.Contracts.Messages;

namespace Shop.Ordering.Domain;

public enum OrderStatus { Pending, StockReserved, Confirmed, Failed, Cancelled }

public sealed class OrderItem
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public long UnitPriceCents { get; set; }
}

/// <summary>
/// Заказ и его конечный автомат. Каждый метод On*/Cancel/Timeout возвращает сообщения, которые нужно отправить
/// в ответ (команды саги и уведомления). Автомат намеренно не знает ни о базе, ни о брокерах — его легко тестировать.
/// </summary>
public sealed class Order
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public OrderStatus Status { get; set; }
    public long TotalCents { get; set; }
    public string? FailureReason { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public long Version { get; set; }
    public List<OrderItem> Items { get; set; } = [];

    public bool IsTerminal => Status is OrderStatus.Confirmed or OrderStatus.Failed or OrderStatus.Cancelled;

    public IReadOnlyList<OrderLine> Lines => Items.Select(i => new OrderLine(i.ProductId, i.Quantity, i.UnitPriceCents)).ToList();

    public static Order Create(Guid userId, IEnumerable<OrderItem> items, DateTimeOffset now, string? idempotencyKey = null)
    {
        var list = items.ToList();
        if (list.Count == 0)
            throw new ArgumentException("В заказе нет позиций", nameof(items));
        if (list.Any(i => i.Quantity <= 0 || i.UnitPriceCents < 0))
            throw new ArgumentException("Некорректное количество или цена", nameof(items));
        if (list.Select(i => i.ProductId).Distinct().Count() != list.Count)
            throw new ArgumentException("Товар встречается дважды", nameof(items));

        var id = Guid.CreateVersion7();
        foreach (var i in list)
            i.OrderId = id;
        return new Order
        {
            Id = id, UserId = userId, Status = OrderStatus.Pending, Items = list, IdempotencyKey = idempotencyKey,
            TotalCents = list.Sum(i => checked(i.UnitPriceCents * i.Quantity)),
            CreatedAt = now, UpdatedAt = now, Version = 1,
        };
    }

    private void Move(OrderStatus to, DateTimeOffset now, string? reason = null)
    {
        Status = to;
        FailureReason = reason;
        UpdatedAt = now;
        Version++;
    }

    /// <summary>Остатки зарезервированы: просим списать деньги. Если заказ уже закрыт, резерв «опоздал» — снимаем его.</summary>
    public IReadOnlyList<Message> OnStockReserved(DateTimeOffset now)
    {
        switch (Status)
        {
            case OrderStatus.Pending:
                Move(OrderStatus.StockReserved, now);
                return [new ChargePayment(Id, TotalCents)];
            case OrderStatus.Failed or OrderStatus.Cancelled:
                return [new ReleaseStock(Id)];
            default:
                return [];   // повтор
        }
    }

    public IReadOnlyList<Message> OnStockRejected(string reason, DateTimeOffset now)
    {
        if (Status != OrderStatus.Pending)
            return [];
        Move(OrderStatus.Failed, now, reason);
        return [new OrderFailed(Id, UserId, reason)];
    }

    /// <summary>Оплата прошла. Если заказ к этому времени уже отменён или истёк, деньги нужно вернуть.</summary>
    public IReadOnlyList<Message> OnPaymentSucceeded(DateTimeOffset now)
    {
        switch (Status)
        {
            case OrderStatus.StockReserved:
                Move(OrderStatus.Confirmed, now);
                return [new OrderConfirmed(Id, UserId, TotalCents)];
            case OrderStatus.Failed or OrderStatus.Cancelled:
                return [new RefundPayment(Id)];
            default:
                return [];
        }
    }

    public IReadOnlyList<Message> OnPaymentFailed(string reason, DateTimeOffset now)
    {
        if (Status != OrderStatus.StockReserved)
            return [];
        Move(OrderStatus.Failed, now, reason);
        return [new ReleaseStock(Id), new OrderFailed(Id, UserId, reason)];
    }

    /// <returns>null, если отменить нельзя (заказ уже завершён).</returns>
    public IReadOnlyList<Message>? Cancel(DateTimeOffset now)
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.StockReserved))
            return null;
        Move(OrderStatus.Cancelled, now, "Отменён клиентом");
        // Резерв может быть уже сделан или ещё в пути: ReleaseStock безопасен в обоих случаях (см. OnStockReserved).
        return [new ReleaseStock(Id), new OrderFailed(Id, UserId, FailureReason!)];
    }

    /// <summary>Сага зависла (не пришёл ответ вовремя): закрываем заказ и компенсируем.</summary>
    public IReadOnlyList<Message> Timeout(DateTimeOffset now)
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.StockReserved))
            return [];
        Move(OrderStatus.Failed, now, "Превышено время ожидания");
        return [new ReleaseStock(Id), new OrderFailed(Id, UserId, FailureReason!)];
    }

    public OrderStatusChanged ToStatusEvent() => new(Id, UserId, Status.ToString(), TotalCents, Lines, Version);
}
