using System.Collections.Concurrent;

namespace Tasks.InterviewTasks.Task107_Outbox.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 107. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Подписчики идемпотентны? (Должны быть: outbox даёт доставку «хотя бы
//     один раз».)
//   • Что делать с сообщением, которое падает всегда («ядовитое»)? Оно
//     навсегда заблокирует свой агрегат.
//   • Сколько экземпляров публикатора? (Если несколько — им нужно делить
//     сообщения: SELECT ... FOR UPDATE SKIP LOCKED или аренда.)
//
// Зачем outbox. «Сохранить заказ, потом опубликовать» ломается, если
// процесс упал между шагами: заказ есть, события нет. «Опубликовать,
// потом сохранить» — наоборот: событие ушло, а заказ откатился. Запись
// события в той же транзакции, что и заказ, делает их атомарными,
// а публикация уже потом догоняет.
//
// Порядок внутри агрегата. Подписчик строит состояние заказа по событиям.
// Если «оплачен» (Id 2) упал, а «отправлен» (Id 3) ушёл, подписчик увидит
// отправку неоплаченного заказа. Поэтому после ошибки остаток агрегата
// пропускается: он уйдёт в следующем вызове вместе с упавшим сообщением.
// Сортировка по Id — явная: репозиторий порядок не обещал.
//
// Параллельность между агрегатами — Parallel.ForEachAsync по группам.
// Одна группа целиком обрабатывается одним телом цикла, поэтому
// сообщения одного агрегата никогда не публикуются одновременно.
//
// Опубликовано, но не помечено. Если процесс упадёт после Publish и до
// MarkPublished, сообщение уйдёт повторно. Это нормально для outbox —
// отсюда требование идемпотентности подписчиков. Но без нужды этого
// допускать не стоит: поэтому при отмене опубликованное всё равно
// помечается. Токен — CancellationToken.None, потому что исходный уже
// отменён, и с ним MarkPublished сразу бы бросил.
//
// Помечаем один раз в конце, а не после каждого сообщения: это один
// запрос к базе вместо сотни. Цена — больше повторов при падении процесса.
//
// Что обычно спрашивают дальше:
//   • Счётчик попыток и «мёртвая» таблица для ядовитых сообщений.
//   • Несколько экземпляров публикатора и порядок между ними.
//   • Вместо опроса таблицы — CDC (Debezium) или LISTEN/NOTIFY.
// ============================================================================

public sealed record OutboxMessage(long Id, string AggregateId, string Payload);

public interface IOutboxRepository
{
    Task<IReadOnlyList<OutboxMessage>> GetPending(int limit, CancellationToken cancellationToken);

    Task MarkPublished(IReadOnlyCollection<long> ids, CancellationToken cancellationToken);
}

public interface IMessageBus
{
    Task Publish(OutboxMessage message, CancellationToken cancellationToken);
}

public sealed record PublishReport(int Published, int Failed, int Skipped);

public class OutboxPublisher
{
    private readonly IOutboxRepository _repository;
    private readonly IMessageBus _bus;
    private readonly int _batchSize;
    private readonly int _maxDegreeOfParallelism;

    public OutboxPublisher(IOutboxRepository repository, IMessageBus bus, int batchSize = 100, int maxDegreeOfParallelism = 4)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDegreeOfParallelism, 1);

        _repository = repository;
        _bus = bus;
        _batchSize = batchSize;
        _maxDegreeOfParallelism = maxDegreeOfParallelism;
    }

    public async Task<PublishReport> PublishPendingAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = await _repository.GetPending(_batchSize, cancellationToken);
        if (pending.Count == 0)
            return new PublishReport(0, 0, 0);

        var groups = pending
            .GroupBy(m => m.AggregateId)
            .Select(g => g.OrderBy(m => m.Id).ToList())
            .ToList();

        var published = new ConcurrentBag<long>();
        var failed = 0;
        var skipped = 0;

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = _maxDegreeOfParallelism,
            CancellationToken = cancellationToken,
        };

        try
        {
            await Parallel.ForEachAsync(groups, options, async (messages, ct) =>
            {
                for (var i = 0; i < messages.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        await _bus.Publish(messages[i], ct);
                        published.Add(messages[i].Id);
                    }
                    catch (Exception) when (!ct.IsCancellationRequested)
                    {
                        Interlocked.Increment(ref failed);
                        Interlocked.Add(ref skipped, messages.Count - i - 1);
                        return; // остаток агрегата ждёт следующего вызова
                    }
                }
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Опубликованное нужно пометить, иначе оно уйдёт второй раз.
            if (!published.IsEmpty)
                await _repository.MarkPublished(Sorted(published), CancellationToken.None);
            throw;
        }

        if (!published.IsEmpty)
            await _repository.MarkPublished(Sorted(published), cancellationToken);

        return new PublishReport(published.Count, failed, skipped);
    }

    private static long[] Sorted(ConcurrentBag<long> ids) => ids.Order().ToArray();
}
