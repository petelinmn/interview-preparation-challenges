using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Shop.BuildingBlocks.Messaging;

/// <summary>
/// Читает неотправленные записи outbox и публикует их в брокеры. Запись помечается отправленной только после
/// подтверждения брокера, поэтому при сбое сообщение уйдёт повторно (at-least-once) — потребители идемпотентны.
/// FOR UPDATE SKIP LOCKED позволяет запускать несколько экземпляров сервиса: они не берут одни и те же строки.
/// </summary>
public sealed class OutboxPublisher<TDb>(
    IServiceScopeFactory scopes,
    IRabbitPublisher rabbit,
    IKafkaPublisher kafka,
    IOptions<InfraOptions> infra,
    ILogger<OutboxPublisher<TDb>> log) : BackgroundService where TDb : DbContext
{
    public const int BatchSize = 200;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var sent = 0;
            try
            {
                sent = await PublishBatchAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                log.LogWarning(e, "Outbox: ошибка публикации, повтор");
            }

            if (sent == 0)
            {
                try { await Task.Delay(infra.Value.OutboxPollMs, ct); }
                catch (OperationCanceledException) { return; }
            }
        }
    }

    public async Task<int> PublishBatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var batch = await db.Set<OutboxMessage>()
            .FromSqlRaw($"""SELECT * FROM {OutboxModel.OutboxTable} WHERE "SentAt" IS NULL ORDER BY "Id" LIMIT {BatchSize} FOR UPDATE SKIP LOCKED""")
            .ToListAsync(ct);

        // Все сообщения пачки уходят параллельно: каждая публикация ждёт подтверждения брокера, и по одной это было бы
        // 1 / (задержка подтверждения) сообщений в секунду. Вызовы Kafka стартуют строго по порядку Id, поэтому порядок
        // внутри партиции сохраняется (идемпотентный продюсер). Если часть пачки упала, остальные всё равно помечаются
        // отправленными, а упавшие уйдут в следующий проход: доставка «как минимум один раз», потребители идемпотентны.
        var sends = batch.Select(async m =>
        {
            try
            {
                if (m.Destination == Destinations.Rabbit)
                    await rabbit.PublishAsync(m.Type, m.MessageId, m.Payload, m.TraceParent, ct);
                else
                    await kafka.PublishAsync(m.Target, m.Key ?? "", m.MessageId, m.Type, m.Payload, m.TraceParent, ct);
                m.SentAt = DateTimeOffset.UtcNow;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                m.Attempts++;
                log.LogWarning(e, "Outbox: не удалось отправить {Type} #{Id} (попытка {Attempts})", m.Type, m.Id, m.Attempts);
            }
        }).ToList();
        await Task.WhenAll(sends);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return batch.Count(m => m.SentAt is not null);
    }
}
