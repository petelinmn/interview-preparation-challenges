using Microsoft.EntityFrameworkCore;
using Shop.BuildingBlocks.Messaging;
using Shop.Catalog.Data;
using Shop.Catalog.Domain;
using Shop.Contracts.Messages;

namespace Shop.Catalog.Features;

/// <summary>
/// Резерв остатков. Строки товаров блокируются FOR UPDATE в порядке Id (одинаковый порядок исключает взаимные блокировки),
/// поэтому два заказа не могут одновременно «увидеть» один и тот же свободный остаток.
/// </summary>
public sealed class ReserveStockHandler(CatalogDb db, ProductCache cache, ILogger<ReserveStockHandler> log)
    : IMessageHandler<ReserveStock>
{
    public async Task HandleAsync(ReserveStock message, CancellationToken ct)
    {
        var touched = new List<Guid>();
        var done = await Inbox.RunOnceAsync(db, message.MessageId, nameof(ReserveStock), async () =>
        {
            if (await db.Reservations.AnyAsync(r => r.OrderId == message.OrderId, ct))
            {
                db.EnqueueRabbit(new StockReserved(message.OrderId));   // повторный запрос по тому же заказу: резерв уже есть
                return;
            }

            var lines = StockLines.Merge(message.Items);
            var ids = lines.Select(l => l.ProductId).ToArray();
            var products = (await db.Products
                    .FromSqlInterpolated($"""SELECT * FROM products WHERE "Id" = ANY({ids}) ORDER BY "Id" FOR UPDATE""")
                    .ToListAsync(ct))
                .ToDictionary(p => p.Id);

            foreach (var (productId, quantity) in lines)
            {
                if (!products.TryGetValue(productId, out var p))
                {
                    db.EnqueueRabbit(new StockRejected(message.OrderId, $"Товар {productId} не найден"));
                    return;
                }

                if (p.Available < quantity)
                {
                    db.EnqueueRabbit(new StockRejected(message.OrderId,
                        $"Недостаточно товара «{p.Name}»: нужно {quantity}, доступно {p.Available}"));
                    return;
                }
            }

            foreach (var (productId, quantity) in lines)
            {
                var p = products[productId];
                p.TryReserve(quantity);
                db.Reservations.Add(new StockReservation { OrderId = message.OrderId, ProductId = productId, Quantity = quantity });
                db.EnqueueKafka(Topics.ProductEvents, p.Id.ToString(), p.ToEvent());
                touched.Add(p.Id);
            }

            db.EnqueueRabbit(new StockReserved(message.OrderId));
        }, ct);

        if (done)
            await cache.InvalidateAsync(touched, ct);
        else
            log.LogInformation("ReserveStock {MessageId} уже обработан, пропуск", message.MessageId);
    }
}

/// <summary>Компенсация: снимает резерв заказа. Если резерва нет (заказ упал до резервирования), ничего не делает.</summary>
public sealed class ReleaseStockHandler(CatalogDb db, ProductCache cache) : IMessageHandler<ReleaseStock>
{
    public async Task HandleAsync(ReleaseStock message, CancellationToken ct)
    {
        var touched = new List<Guid>();
        var done = await Inbox.RunOnceAsync(db, message.MessageId, nameof(ReleaseStock), async () =>
        {
            touched.AddRange(await StockRelease.ApplyAsync(db, message.OrderId, commit: false, ct));
        }, ct);

        if (done)
            await cache.InvalidateAsync(touched, ct);
    }
}

/// <summary>Заказ подтверждён: резерв становится окончательным списанием.</summary>
public sealed class OrderConfirmedHandler(CatalogDb db, ProductCache cache) : IMessageHandler<OrderConfirmed>
{
    public async Task HandleAsync(OrderConfirmed message, CancellationToken ct)
    {
        var touched = new List<Guid>();
        var done = await Inbox.RunOnceAsync(db, message.MessageId, nameof(OrderConfirmed), async () =>
        {
            touched.AddRange(await StockRelease.ApplyAsync(db, message.OrderId, commit: true, ct));
        }, ct);

        if (done)
            await cache.InvalidateAsync(touched, ct);
    }
}

internal static class StockRelease
{
    /// <summary>Применяет резервы заказа: либо снимает (компенсация), либо списывает (подтверждение). Резервы удаляются.</summary>
    public static async Task<List<Guid>> ApplyAsync(CatalogDb db, Guid orderId, bool commit, CancellationToken ct)
    {
        var reservations = await db.Reservations.Where(r => r.OrderId == orderId).OrderBy(r => r.ProductId).ToListAsync(ct);
        if (reservations.Count == 0)
            return [];

        var ids = reservations.Select(r => r.ProductId).ToArray();
        var products = (await db.Products
                .FromSqlInterpolated($"""SELECT * FROM products WHERE "Id" = ANY({ids}) ORDER BY "Id" FOR UPDATE""")
                .ToListAsync(ct))
            .ToDictionary(p => p.Id);

        foreach (var r in reservations)
        {
            var p = products[r.ProductId];
            if (commit)
                p.CommitReservation(r.Quantity);
            else
                p.Release(r.Quantity);
            db.EnqueueKafka(Topics.ProductEvents, p.Id.ToString(), p.ToEvent());
        }

        db.Reservations.RemoveRange(reservations);
        return ids.ToList();
    }
}
