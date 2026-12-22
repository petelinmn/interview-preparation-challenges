namespace Tasks.InterviewTasks.Task103_StockReservation.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 103. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Резерв всё-или-ничего или можно частично?
//   • Сколько экземпляров сервиса? (Если больше одного, lock в памяти
//     бесполезен.)
//   • Как часто бывают конфликты? Популярный товар на распродаже —
//     это сотни конфликтов в секунду.
//
// Почему не lock. Lock защищает только потоки одного процесса. Второй
// сервер о нём не знает. Защищать нужно данные там, где они лежат, —
// в базе.
//
// Оптимистичная блокировка: читаем без блокировки, запоминаем Version,
// при записи база проверяет «Version всё ещё тот» (UPDATE ... WHERE
// Version = @v). Если нет — кто-то успел раньше, наше решение
// принималось по устаревшим данным. Поэтому при конфликте нельзя
// просто повторить Save: нужно перечитать и заново проверить остатки.
// Ответ может измениться на OutOfStock — это правильно.
//
// Пессимистичная блокировка (SELECT ... FOR UPDATE) не даёт конфликтов,
// но держит блокировку всё время операции и под нагрузкой выстраивает
// очередь. Оптимистичная дешевле, когда конфликты редки.
//
// Все проверки — до Save. Save вызывается один раз со всеми позициями:
// иначе при ошибке на третьей позиции первые две уже списаны.
//
// Повтор только для ConcurrencyException. Ошибка сети или базы — это
// не «данные устарели», её повтор — отдельное решение (задача 15).
//
// Что обычно спрашивают дальше:
//   • Пауза со случайным разбросом между попытками (jitter), чтобы
//     конфликтующие запросы не повторялись синхронно.
//   • Резерв с истечением: зарезервировали, но заказ не оплачен.
//   • Атомарный UPDATE ... SET Available = Available - @q
//     WHERE Available >= @q — без версии и без повторов.
// ============================================================================

public sealed record StockItem(string Sku, int Available, long Version);

public interface IStockRepository
{
    Task<IReadOnlyDictionary<string, StockItem>> Get(IReadOnlyCollection<string> skus);

    /// <summary>Атомарно сохраняет все позиции или бросает ConcurrencyException,
    /// если Version хотя бы одной не совпадает с текущей.</summary>
    Task Save(IReadOnlyList<StockItem> changed);
}

public class ConcurrencyException : Exception;

public sealed record ReservationLine(string Sku, int Quantity);

public enum ReservationStatus
{
    Reserved,
    OutOfStock,
    UnknownSku,
    Conflict,
}

public sealed record ReservationResult(ReservationStatus Status, IReadOnlyList<string> ProblemSkus);

public class StockReservationService
{
    private readonly IStockRepository _repository;
    private readonly int _maxAttempts;

    public StockReservationService(IStockRepository repository, int maxAttempts = 3)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);

        _repository = repository;
        _maxAttempts = maxAttempts;
    }

    public async Task<ReservationResult> ReserveAsync(IReadOnlyList<ReservationLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var order = new List<string>();               // Sku в порядке первого появления
        var requested = new Dictionary<string, int>();
        foreach (var line in lines)
        {
            ArgumentNullException.ThrowIfNull(line, nameof(lines));
            if (line.Quantity <= 0)
                throw new ArgumentException($"Quantity of {line.Sku} must be positive.", nameof(lines));

            if (requested.TryGetValue(line.Sku, out var qty))
            {
                requested[line.Sku] = qty + line.Quantity;
            }
            else
            {
                requested[line.Sku] = line.Quantity;
                order.Add(line.Sku);
            }
        }

        if (order.Count == 0)
            return new ReservationResult(ReservationStatus.Reserved, []);

        for (var attempt = 1; attempt <= _maxAttempts; attempt++)
        {
            var stock = await _repository.Get(order);

            var unknown = order.Where(sku => !stock.ContainsKey(sku)).ToList();
            if (unknown.Count > 0)
                return new ReservationResult(ReservationStatus.UnknownSku, unknown);

            var shortage = order.Where(sku => stock[sku].Available < requested[sku]).ToList();
            if (shortage.Count > 0)
                return new ReservationResult(ReservationStatus.OutOfStock, shortage);

            var changed = order
                .Select(sku => stock[sku] with { Available = stock[sku].Available - requested[sku] })
                .ToList();

            try
            {
                await _repository.Save(changed);
                return new ReservationResult(ReservationStatus.Reserved, []);
            }
            catch (ConcurrencyException)
            {
                // Кто-то изменил позиции после нашего чтения. Перечитываем.
            }
        }

        return new ReservationResult(ReservationStatus.Conflict, []);
    }
}
