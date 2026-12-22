namespace Tasks.InterviewTasks.Task127_RecentlyViewed;

// ============================================================================
// Задача 127: блок «Вы недавно смотрели»
// ============================================================================
//
// Контекст. На странице товара показывается полоска «Вы недавно смотрели»:
// последние товары, которые открывал этот пользователь. Список хранится
// в памяти сервиса, запросы идут из многих потоков.
//
// Требования:
//   1. Add(userId, productId) отмечает просмотр. productId пустой ->
//      ArgumentException.
//   2. Повторный просмотр того же товара не создаёт дубль: товар
//      переезжает в начало списка.
//   3. У пользователя хранится не больше capacity товаров. Лишний —
//      самый давний — выкидывается.
//   4. Get(userId, count) возвращает до count товаров, от самого свежего
//      к самому давнему. Неизвестный пользователь -> пустой список.
//      count < 1 -> ArgumentOutOfRangeException.
//   5. Возвращённый список — копия: последующие Add его не меняют.
//   6. Remove(userId, productId) убирает товар (например, его сняли
//      с продажи). Если товара нет — ничего не происходит.
//   7. Пользователь с пустым списком не хранится (TrackedUsers).
//   8. Все методы потокобезопасны.
//   9. capacity < 1 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Сколько пользователей? Список
//     переживает перезапуск сервиса? Серверов несколько?)
//   • Какая структура данных подходит, если capacity — 10? А если 10 000?
//   • Почему Get должен вернуть копию, а не внутренний список?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task127"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Dictionary<long, List<string>>, новые товары — в начало списка.
//   2. Для маленького capacity Remove + Insert(0, ...) — нормально.
//   3. Один lock на всё — проще всего и для этой задачи достаточно.
// ============================================================================

public class RecentlyViewed
{
    public RecentlyViewed(int capacity = 10)
    {
        throw new NotImplementedException();
    }

    public int TrackedUsers => throw new NotImplementedException();

    public void Add(long userId, string productId)
    {
        throw new NotImplementedException();
    }

    public IReadOnlyList<string> Get(long userId, int count)
    {
        throw new NotImplementedException();
    }

    public void Remove(long userId, string productId)
    {
        throw new NotImplementedException();
    }
}
