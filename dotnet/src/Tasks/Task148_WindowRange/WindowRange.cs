namespace Tasks.Task148_WindowRange;

// ============================================================================
// Задача 148: минимум и максимум в скользящем окне (SortedSet как мультимножество)
// ============================================================================
//
// Контекст. Мониторинг хранит последние измерения. Нужно в любой момент знать
// наименьшее и наибольшее значение окна. Значения повторяются.
//
// Требования:
//   1. Add(value) — добавляет измерение в конец окна.
//   2. RemoveOldest() — выкидывает самое давнее измерение и возвращает его.
//      Окно пусто -> InvalidOperationException.
//   3. Min, Max — O(log n); окно пусто -> InvalidOperationException.
//   4. Count — размер окна.
//   5. Повторяющиеся значения учитываются отдельно: после Add(5), Add(5),
//      RemoveOldest() значение 5 всё ещё в окне.
//
// Подумай, прежде чем писать:
//   • SortedSet не хранит дубликаты. Как сделать из него мультимножество?
//     (Ключ — пара (значение, порядковый номер) или словарь значение->счётчик.)
//   • У SortedDictionary нет Max за O(log n), LINQ Last() перебирает все
//     элементы. А у SortedSet есть Min и Max — почему они быстрые?
//   • Чем это лучше монотонной деки (задача 62) и чем хуже?
//     (Дека — O(1), но только для окна фиксированного размера.)
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task148_"
// ============================================================================

public sealed class WindowRange
{
    public int Count => throw new NotImplementedException();

    public int Min => throw new NotImplementedException();

    public int Max => throw new NotImplementedException();

    public void Add(int value) => throw new NotImplementedException();

    public int RemoveOldest() => throw new NotImplementedException();
}
