namespace Tasks.InterviewTasks.Task103_StockReservation;

// ============================================================================
// Задача 103: резерв товара с оптимистичной блокировкой
// ============================================================================
//
// Контекст. При оформлении заказа товар нужно зарезервировать на складе.
// Заказы оформляются одновременно с разных серверов, поэтому lock в памяти
// не поможет. У каждой складской позиции есть Version: Save записывает
// изменения, только если никто не поменял позицию после чтения
// (оптимистичная блокировка).
//
// Требования:
//   1. Строки с одинаковым Sku суммируются. Quantity <= 0 ->
//      ArgumentException. lines == null -> ArgumentNullException.
//      Пустой список -> Reserved, репозиторий не вызывается.
//   2. Все позиции читаются одним вызовом Get.
//   3. Каких-то Sku нет на складе -> UnknownSku, ProblemSkus — эти Sku
//      в порядке первого появления в lines. Save не вызывается.
//   4. Каких-то позиций не хватает -> OutOfStock, ProblemSkus — эти Sku
//      в порядке первого появления. Save не вызывается: всё или ничего.
//      (Если есть и неизвестные, и нехватка, ответ — UnknownSku.)
//   5. Иначе в Save передаются изменённые позиции: Available уменьшен
//      на заказанное, Version — ТОТ ЖЕ, что был прочитан. По нему
//      репозиторий проверяет, что позицию никто не менял.
//   6. Save бросил ConcurrencyException -> всё повторяется с чтения
//      (остатки могли измениться, и ответ может стать OutOfStock).
//      Всего не больше maxAttempts попыток, потом -> Conflict
//      с пустым ProblemSkus.
//   7. Любая другая ошибка Get или Save пробрасывается без повтора.
//   8. repository == null -> ArgumentNullException. maxAttempts < 1 ->
//      ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Резерв всё-или-ничего или
//     частичный? Сколько серверов? Что делать при постоянных конфликтах?)
//   • Почему lock или SemaphoreSlim здесь не решают задачу?
//   • Почему при конфликте нужно перечитать данные, а не просто повторить
//     Save?
//   • Чем оптимистичная блокировка лучше и хуже пессимистичной
//     (SELECT ... FOR UPDATE)?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task103"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Сгруппируй строки в словарь Sku -> количество, сохраняя порядок
//      первого появления (List ключей рядом со словарём).
//   2. Цикл for по попыткам, внутри — одна попытка целиком:
//      прочитать, проверить, сохранить.
//   3. item with { Available = item.Available - qty }.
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
    public StockReservationService(IStockRepository repository, int maxAttempts = 3)
    {
        throw new NotImplementedException();
    }

    public Task<ReservationResult> ReserveAsync(IReadOnlyList<ReservationLine> lines)
    {
        throw new NotImplementedException();
    }
}
