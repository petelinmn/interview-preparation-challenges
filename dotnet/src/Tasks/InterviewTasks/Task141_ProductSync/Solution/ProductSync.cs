namespace Tasks.InterviewTasks.Task141_ProductSync.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 141. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Товары, исчезнувшие из ленты: удалять, скрывать или оставлять?
//     Это отдельный проход (сравнить множества Sku), здесь не нужен.
//   • Лента меняется во время чтения (смещение страниц)? Курсор на
//     уникальном ключе устойчив, номер страницы — нет.
//
// Разбор.
//   • Последовательность. Следующий курсор известен только после чтения
//     предыдущей страницы, поэтому страницы нельзя читать параллельно.
//   • Пачка вместо N+1. Один GetManyAsync на страницу заменяет сотню
//     запросов «есть ли такой Sku».
//   • Сравнение. Записи — record, поэтому сравнение по значению даёт
//     «изменилось ли что-то» одной строкой. Писать только изменённое
//     разгружает хранилище при ежедневной синхронизации «почти без
//     изменений».
//   • Защита от зацикливания. Ошибка поставщика, отдающего один и тот же
//     курсор, без проверки превращается в бесконечную работу и растущий
//     счёт за трафик.
//   • Идемпотентность. Upsert по Sku можно повторять: упавшая на середине
//     синхронизация просто запускается заново.
//
// Что обычно спрашивают дальше:
//   • Как читать следующую страницу, пока пишется предыдущая (конвейер)?
//   • Как возобновлять с места остановки (сохранять курсор)?
// ============================================================================

public sealed record FeedProduct(string Sku, string Name, decimal Price);

public sealed record FeedPage(IReadOnlyList<FeedProduct> Items, string? NextCursor);

public sealed record ProductRecord(string Sku, string Name, decimal Price);

public interface IProductFeed
{
    Task<FeedPage> GetPageAsync(string? cursor, CancellationToken ct);
}

public interface IProductStore
{
    Task<IReadOnlyDictionary<string, ProductRecord>> GetManyAsync(
        IReadOnlyCollection<string> skus, CancellationToken ct);

    Task UpsertManyAsync(IReadOnlyCollection<ProductRecord> products, CancellationToken ct);
}

public sealed record SyncReport(int Pages, int Added, int Updated, int Unchanged, int Skipped);

public class ProductSync
{
    private readonly IProductFeed _feed;
    private readonly IProductStore _store;
    private readonly int _batchSize;

    public ProductSync(IProductFeed feed, IProductStore store, int batchSize = 100)
    {
        _feed = feed ?? throw new ArgumentNullException(nameof(feed));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);
        _batchSize = batchSize;
    }

    public async Task<SyncReport> SyncAsync(CancellationToken ct = default)
    {
        int pages = 0, added = 0, updated = 0, unchanged = 0, skipped = 0;
        var seenCursors = new HashSet<string>();
        string? cursor = null;

        do
        {
            var page = await _feed.GetPageAsync(cursor, ct);
            pages++;

            var latest = new Dictionary<string, ProductRecord>();
            foreach (var item in page.Items)
            {
                if (string.IsNullOrWhiteSpace(item.Sku) || string.IsNullOrWhiteSpace(item.Name) || item.Price < 0)
                {
                    skipped++;
                    continue;
                }

                if (latest.ContainsKey(item.Sku))
                    skipped++; // более ранний дубль в этой странице
                latest[item.Sku] = new ProductRecord(item.Sku, item.Name, item.Price);
            }

            if (latest.Count > 0)
            {
                var existing = await _store.GetManyAsync(latest.Keys.ToList(), ct);
                var changed = new List<ProductRecord>();
                foreach (var product in latest.Values)
                {
                    if (!existing.TryGetValue(product.Sku, out var current))
                    {
                        added++;
                        changed.Add(product);
                    }
                    else if (current != product)
                    {
                        updated++;
                        changed.Add(product);
                    }
                    else
                    {
                        unchanged++;
                    }
                }

                foreach (var batch in changed.Chunk(_batchSize))
                    await _store.UpsertManyAsync(batch, ct);
            }

            cursor = page.NextCursor;
            if (cursor is not null && !seenCursors.Add(cursor))
                throw new InvalidOperationException($"Лента зациклилась: курсор {cursor} уже был");
        }
        while (cursor is not null);

        return new SyncReport(pages, added, updated, unchanged, skipped);
    }
}
