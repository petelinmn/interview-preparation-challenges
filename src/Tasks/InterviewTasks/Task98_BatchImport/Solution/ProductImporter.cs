namespace Tasks.InterviewTasks.Task98_BatchImport.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 98. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Плохая строка — пропускаем или останавливаем весь импорт?
//   • Нужна ли атомарность: «весь файл или ничего»? (Тогда пачки не спасут,
//     нужна транзакция или staging-таблица.)
//   • Что делать при повторной загрузке того же файла? (Upsert по Sku.)
//   • Сколько строк в файле, какой размер пачки выдерживает база?
//
// Почему не ToListAsync + Chunk. Миллион строк в памяти — это сотни
// мегабайт, и первая запись в базу начнётся только после чтения всего
// файла. await foreach читает строку за строкой, а пачка сбрасывается,
// как только набралась.
//
// Новый список на каждую пачку. Если вызвать batch.Clear() после
// InsertBatch, репозиторий, который сохранил ссылку (или ещё читает
// список в фоне), увидит пустой или чужой список. Это классическая
// ошибка «переиспользовал буфер».
//
// Номера строк храним рядом с пачкой: при окончательной ошибке нужно
// сообщить, какие строки не записались.
//
// Повтор. Любая ошибка, кроме отмены, повторяется один раз. Фильтр
// `when (!ct.IsCancellationRequested)` не даёт перехватить отмену:
// OperationCanceledException вылетает наружу без повтора.
//
// Дубликаты: HashSet с StringComparer.OrdinalIgnoreCase. Sku попадает
// в него, когда строка принята (даже если её пачка потом упала): это
// дубль в файле, а не в базе.
//
// Пачки пишутся последовательно. Параллельная запись быстрее, но ломает
// порядок и требует держать в памяти несколько пачек. Если интервьюер
// попросит ускорить — Channel<T> с ограниченной ёмкостью (задача 22) или
// Parallel.ForEachAsync по пачкам с лимитом.
//
// Что обычно спрашивают дальше:
//   • Повтор «половины» пачки. Если вторая попытка упала, часть строк могла
//     записаться. Нужна идемпотентная запись (upsert) или транзакция на
//     пачку.
//   • Возобновление после падения процесса: сохранять номер последней
//     записанной строки.
//   • Экспоненциальная пауза между попытками (задача 15).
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
    private const int MaxAttempts = 2;

    private readonly IProductRepository _repository;
    private readonly int _batchSize;

    public ProductImporter(IProductRepository repository, int batchSize = 100)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);

        _repository = repository;
        _batchSize = batchSize;
    }

    public async Task<ImportReport> ImportAsync(IAsyncEnumerable<ProductRow> rows, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rows);
        cancellationToken.ThrowIfCancellationRequested();

        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rejected = new List<RejectedRow>();
        var failedRows = new List<int>();
        var imported = 0;

        var batch = new List<ProductRow>(_batchSize);
        var batchRowNumbers = new List<int>(_batchSize);
        var rowNumber = 0;

        await foreach (var row in rows.WithCancellation(cancellationToken))
        {
            rowNumber++;

            var reason = Validate(row, seenSkus);
            if (reason is not null)
            {
                rejected.Add(new RejectedRow(rowNumber, reason));
                continue;
            }

            seenSkus.Add(row.Sku);
            batch.Add(row);
            batchRowNumbers.Add(rowNumber);

            if (batch.Count == _batchSize)
            {
                imported += await FlushAsync(batch, batchRowNumbers, failedRows, cancellationToken);
                batch = new List<ProductRow>(_batchSize); // новый список, а не Clear()
                batchRowNumbers = new List<int>(_batchSize);
            }
        }

        if (batch.Count > 0)
            imported += await FlushAsync(batch, batchRowNumbers, failedRows, cancellationToken);

        return new ImportReport(imported, rejected, failedRows);
    }

    private static string? Validate(ProductRow? row, HashSet<string> seenSkus)
    {
        if (row is null || string.IsNullOrWhiteSpace(row.Sku)) return RejectReasons.EmptySku;
        if (string.IsNullOrWhiteSpace(row.Name)) return RejectReasons.EmptyName;
        if (row.Price <= 0) return RejectReasons.InvalidPrice;
        if (seenSkus.Contains(row.Sku)) return RejectReasons.DuplicateSku;
        return null;
    }

    /// <returns>Сколько строк записано: размер пачки или 0.</returns>
    private async Task<int> FlushAsync(
        List<ProductRow> batch,
        List<int> rowNumbers,
        List<int> failedRows,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _repository.InsertBatch(batch, cancellationToken);
                return batch.Count;
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested && attempt < MaxAttempts)
            {
                // Повторим ещё раз. В реальном коде — лог и пауза.
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                failedRows.AddRange(rowNumbers);
                return 0;
            }
        }
    }
}
