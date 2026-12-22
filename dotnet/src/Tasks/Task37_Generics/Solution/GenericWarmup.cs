namespace Tasks.Task37_Generics.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 37. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Без ограничения компилятор знает про T только то, что он object, и не даёт
// ни сравнивать, ни складывать. "where T : IComparable<T>" разрешает CompareTo.
//
// where T : class — ссылочный тип; struct — значимый; notnull — не допускает
// null (нужно для ключа словаря); new() — есть публичный конструктор без
// параметров.
//
// Для значимых T рантайм создаёт отдельный код (List<int> хранит int без
// упаковки). Старый ArrayList хранит object: значения упаковываются, а типы
// проверяются только во время выполнения.
//
// T выводится из аргументов: MaxOf(new[] { 1, 2 }) -> T = int.
//
// В .NET 7+ для чисел есть и обобщённая математика (INumber<T>).
// ============================================================================

public sealed record Pair<TFirst, TSecond>(TFirst First, TSecond Second)
{
    public Pair<TSecond, TFirst> Swapped() => new(Second, First);
}

public static class GenericWarmup
{
    public static T MaxOf<T>(IEnumerable<T> items) where T : IComparable<T>
    {
        using var enumerator = items.GetEnumerator();
        if (!enumerator.MoveNext()) throw new InvalidOperationException("Sequence is empty.");

        var max = enumerator.Current;
        while (enumerator.MoveNext())
        {
            if (enumerator.Current.CompareTo(max) > 0) max = enumerator.Current;
        }

        return max;
    }

    public static int IndexOfFirst<T>(IEnumerable<T> items, Func<T, bool> predicate)
    {
        var index = 0;
        foreach (var item in items)
        {
            if (predicate(item)) return index;
            index++;
        }

        return -1;
    }

    public static Dictionary<TKey, int> CountBy<T, TKey>(IEnumerable<T> items, Func<T, TKey> keySelector)
        where TKey : notnull
    {
        var counts = new Dictionary<TKey, int>();
        foreach (var item in items)
        {
            var key = keySelector(item);
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }

        return counts;
    }
}
