namespace Tasks.InterviewTasks.Task98_BatchImport;

// ============================================================================
// Задача 98: импорт товаров в базу пачками
// ============================================================================
//
// Контекст. Поставщик присылает прайс-лист на миллионы строк. Строки
// читаются потоком (IAsyncEnumerable), их нужно проверить и записать
// в базу. Вставлять по одной строке слишком медленно, а загрузить весь
// файл в память нельзя.
//
// Требования:
//   1. Строки читаются лениво. В памяти одновременно не больше одной
//      пачки: первая пачка пишется в базу до того, как источник дочитан
//      до конца.
//   2. Пачки ровно по batchSize строк, последняя — сколько осталось.
//      Пустую пачку в базу не отправлять.
//   3. Проверка строк. Номер строки считается с 1 по порядку в источнике.
//      Причины отказа (константы RejectReasons), проверяются в этом порядке:
//        • Sku пустой или из пробелов -> EmptySku;
//        • Name пустой или из пробелов -> EmptyName;
//        • Price <= 0 -> InvalidPrice;
//        • Sku уже встречался среди принятых строк (без учёта регистра)
//          -> DuplicateSku. Первая строка с таким Sku остаётся.
//      Отклонённые строки в базу не попадают и в Imported не считаются.
//   4. Пачки пишутся по одной, по порядку, без параллельных InsertBatch.
//   5. Если InsertBatch бросил исключение, пачка повторяется один раз.
//      Если упала и вторая попытка, номера строк этой пачки попадают
//      в FailedRows, и импорт продолжается со следующей пачки.
//   6. В InsertBatch каждый раз передаётся новый список: репозиторий может
//      сохранить ссылку на него, и потом этот список менять нельзя.
//   7. cancellationToken передаётся и в чтение источника, и в InsertBatch.
//      Отмена не считается ошибкой пачки: её не повторяют, а
//      OperationCanceledException пробрасывается наружу.
//   8. Imported — сколько строк записано. Rejected и FailedRows идут
//      в порядке номеров строк.
//   9. repository == null или rows == null -> ArgumentNullException.
//      batchSize < 1 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Что делать с плохими строками:
//     пропускать или останавливать весь импорт? Нужна ли транзакция
//     на весь файл? Можно ли перезапустить импорт с середины?)
//   • Почему нельзя сделать rows.ToListAsync() и потом Chunk?
//   • Что сломается, если очищать один и тот же List через Clear()
//     после каждой пачки?
//   • Как не повторять пачку, если ошибка — это отмена?
//   • Если вторая попытка упала, часть строк могла записаться. Что с этим
//     делать в настоящей системе?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task98"
//
// Подсказки, если застрянешь (читай по одной):
//   1. await foreach (var row in rows.WithCancellation(ct)).
//   2. Храни рядом с пачкой номера её строк — они нужны для FailedRows.
//   3. Фильтр catch (Exception) when (!ct.IsCancellationRequested).
// ============================================================================

public sealed record ProductRow(string Sku, string Name, decimal Price);

public interface IProductRepository
{
    Task InsertBatch(IReadOnlyList<ProductRow> batch, CancellationToken cancellationToken);
}

public static class RejectReasons
{
    public const string EmptySku = "empty sku";
    public const string EmptyName = "empty name";
    public const string InvalidPrice = "invalid price";
    public const string DuplicateSku = "duplicate sku";
}

public sealed record RejectedRow(int RowNumber, string Reason);

public sealed record ImportReport(int Imported, IReadOnlyList<RejectedRow> Rejected, IReadOnlyList<int> FailedRows);

public class ProductImporter
{
    public ProductImporter(IProductRepository repository, int batchSize = 100)
    {
        throw new NotImplementedException();
    }

    public Task<ImportReport> ImportAsync(IAsyncEnumerable<ProductRow> rows, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
