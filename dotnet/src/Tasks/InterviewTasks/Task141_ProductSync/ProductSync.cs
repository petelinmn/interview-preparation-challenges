namespace Tasks.InterviewTasks.Task141_ProductSync;

// ============================================================================
// Задача 141: синхронизация каталога товаров из внешней ленты
// ============================================================================
//
// Контекст. Поставщик отдаёт каталог страницами: каждая страница содержит
// товары и курсор следующей (null — страниц больше нет). Нужно привести
// наше хранилище в соответствие с лентой, не перезаписывая то, что не
// изменилось.
//
// Требования (SyncAsync):
//   1. Страницы читаются последовательно: первая с курсором null, затем
//      каждая по NextCursor предыдущей, пока NextCursor не null.
//   2. Если лента вернула курсор, который уже встречался (зацикливание),
//      -> InvalidOperationException.
//   3. Некорректные товары пропускаются и считаются в Skipped: пустой Sku
//      или Name (пробелы тоже пусто), отрицательная Price.
//   4. Если в одной странице один Sku встретился несколько раз, действует
//      последний, а более ранние считаются в Skipped.
//   5. По странице: ОДИН вызов GetManyAsync со всеми Sku страницы. Для
//      каждого товара: нет в хранилище -> Added; есть, но отличается
//      (Name или Price) -> Updated; совпадает -> Unchanged (не пишем).
//   6. Изменённые и новые записываются через UpsertManyAsync пачками не
//      больше batchSize. Если записывать нечего — вызовов Upsert нет.
//   7. Возвращается SyncReport: сколько страниц прочитано и счётчики.
//   8. Исключения ленты и хранилища пробрасываются; ранее записанные
//      страницы остаются (повтор синхронизации безопасен). Токен отмены
//      передаётся во все вызовы.
//   9. batchSize < 1 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Размер каталога? Удалять ли то,
//      чего нет в ленте? Что если лента меняется во время чтения?)
//   • Почему курсор безопаснее номера страницы?
//   • Почему сравнивать с хранилищем пачкой, а не по одному товару?
//   • Чем опасно пропустить защиту от зацикливания курсора?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task141_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. HashSet<string> для виденных курсоров.
//   2. Последний побеждает: словарь Sku -> товар, перезаписываемый по ходу.
//   3. Enumerable.Chunk(batchSize) для пачек записи.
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
    public ProductSync(IProductFeed feed, IProductStore store, int batchSize = 100)
    {
        throw new NotImplementedException();
    }

    public Task<SyncReport> SyncAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
