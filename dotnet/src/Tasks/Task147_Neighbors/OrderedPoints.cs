namespace Tasks.Task147_Neighbors;

// ============================================================================
// Задача 147: соседи в SortedSet (floor / ceiling / nearest)
// ============================================================================
//
// В Java у TreeSet есть floor, ceiling, lower и higher. В SortedSet<T>
// их нет: приходится собирать из GetViewBetween, Min и Max. Сделай обёртку.
//
// Требования (все методы без перебора всего множества; пусто -> null):
//   1. Add(x) — true, если добавлено (дубликаты игнорируются).
//   2. Floor(x)   — наибольший элемент <= x.
//   3. Ceiling(x) — наименьший элемент >= x.
//   4. Lower(x)   — наибольший элемент < x.
//   5. Higher(x)  — наименьший элемент > x.
//   6. Nearest(x) — ближайший по модулю разности; при равенстве — меньший.
//   7. CountInRange(lo, hi) — сколько элементов в [lo, hi] (включительно).
//      lo > hi -> 0.
//
// Подумай, прежде чем писать:
//   • GetViewBetween(lo, hi) бросает ArgumentException при lo > hi. Что вы
//     вернёте, если запрос заведомо пуст?
//   • x + 1 и x - 1 переполняются у int.MaxValue / int.MinValue. Как
//     написать Lower/Higher, не используя x ± 1?
//   • Как избежать выделения копии множества при каждом запросе?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task147_"
// ============================================================================

public sealed class OrderedPoints
{
    public bool Add(int x) => throw new NotImplementedException();

    public int? Floor(int x) => throw new NotImplementedException();

    public int? Ceiling(int x) => throw new NotImplementedException();

    public int? Lower(int x) => throw new NotImplementedException();

    public int? Higher(int x) => throw new NotImplementedException();

    public int? Nearest(int x) => throw new NotImplementedException();

    public int CountInRange(int lo, int hi) => throw new NotImplementedException();
}
