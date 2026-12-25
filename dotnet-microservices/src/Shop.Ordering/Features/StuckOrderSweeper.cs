using Microsoft.EntityFrameworkCore;
using Shop.Ordering.Data;

namespace Shop.Ordering.Features;

public sealed class SweeperOptions
{
    public int IntervalSeconds { get; set; } = 10;
    public int PendingTimeoutSeconds { get; set; } = 60;
    public int StockReservedTimeoutSeconds { get; set; } = 120;
}

/// <summary>
/// Страховка саги: если ответ так и не пришёл (сообщение потеряно, сервис лежал), заказ не должен висеть вечно.
/// Зависший заказ закрывается как Failed, резерв снимается. Время берём из TimeProvider, поэтому в тестах оно управляемо.
/// </summary>
public sealed class StuckOrderSweeper(
    IServiceScopeFactory scopes,
    TimeProvider time,
    Microsoft.Extensions.Options.IOptions<SweeperOptions> options,
    ILogger<StuckOrderSweeper> log) : BackgroundService
{
    public const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.IntervalSeconds), time);
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                try { await SweepOnceAsync(ct); }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "Sweeper: ошибка"); }
            }
        }
        catch (OperationCanceledException)
        {
            // остановка сервиса
        }
    }

    /// <returns>Сколько заказов закрыто по таймауту.</returns>
    public async Task<int> SweepOnceAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderingDb>();
        var saga = scope.ServiceProvider.GetRequiredService<OrderSaga>();
        var now = time.GetUtcNow();
        var pendingCutoff = now.AddSeconds(-options.Value.PendingTimeoutSeconds);
        var reservedCutoff = now.AddSeconds(-options.Value.StockReservedTimeoutSeconds);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var stuck = await db.Orders.FromSqlInterpolated($"""
                SELECT * FROM orders
                WHERE ("Status" = 'Pending' AND "UpdatedAt" < {pendingCutoff})
                   OR ("Status" = 'StockReserved' AND "UpdatedAt" < {reservedCutoff})
                ORDER BY "UpdatedAt" LIMIT {BatchSize} FOR UPDATE SKIP LOCKED
                """).ToListAsync(ct);
        var ids = stuck.Select(o => o.Id).ToList();
        await db.OrderItems.Where(i => ids.Contains(i.OrderId)).LoadAsync(ct);   // позиции подтянутся в order.Items

        foreach (var order in stuck)
        {
            log.LogWarning("Заказ {OrderId} завис в {Status}, закрываю по таймауту", order.Id, order.Status);
            saga.ApplyTo(order, order.Timeout(now));
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return stuck.Count;
    }
}
