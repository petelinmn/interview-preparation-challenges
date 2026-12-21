namespace Tasks.Task85_Sorting.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 85. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Устойчивость: сортировка устойчива, если элементы с равными ключами
// остаются в исходном порядке. Нужна для многоступенчатых сортировок
// («по городу, а внутри — по порядку добавления»).
//   • Enumerable.OrderBy / ThenBy — УСТОЙЧИВЫ (это закреплено в документации).
//   • List<T>.Sort, Array.Sort — НЕ устойчивы (интроспективная сортировка;
//     для маленьких массивов случайно ведёт себя устойчиво, поэтому баг
//     виден только на больших данных).
// Поэтому для устойчивой сортировки на месте проще всего пропустить список через
// OrderBy и записать обратно. Альтернатива — добавить номер позиции как
// последний ключ сравнения.
//
// Многоключевая сортировка: OrderBy(...).ThenBy(...).ThenByDescending(...).
// Нельзя писать несколько OrderBy подряд: каждый следующий OrderBy
// ПЕРЕСОРТИРУЕТ всё заново, и прошлые ключи остаются лишь как
// «подсказка» для устойчивости.
//
// Строки: StringComparer.OrdinalIgnoreCase сравнивает по кодам символов без
// учёта регистра и без культуры: быстро и предсказуемо. Культурное
// сравнение (CurrentCulture) зависит от настроек системы: "ä" может
// идти и после "a", и после "z". Для идентификаторов, ключей и протоколов
// всегда Ordinal; для текста, который видит пользователь, — культурное.
//
// Компаратор: возвращай отрицательное, ноль или положительное число. Нельзя
// `return x - y` для int: переполнение даст неверный знак. Используй
// x.CompareTo(y). Компаратор обязан быть согласованным (транзитивность,
// симметрия), иначе Sort может вести себя непредсказуемо или бросить
// InvalidOperationException.
// ============================================================================

public sealed record Person(string First, string Last, int Age);

public static class SortingWarmup
{
    public static IReadOnlyList<Person> ByLastThenFirst(IEnumerable<Person> people)
    {
        ArgumentNullException.ThrowIfNull(people);

        return people
            .OrderBy(p => p.Last, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.First, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(p => p.Age)
            .ToList();
    }

    public static void StableSort<T>(List<T> list, Comparison<T> comparison)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(comparison);

        var sorted = list.OrderBy(x => x, Comparer<T>.Create(comparison)).ToList();
        list.Clear();
        list.AddRange(sorted);
    }
}

public sealed class LengthThenAlphaComparer : IComparer<string?>
{
    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;

        var byLength = x.Length.CompareTo(y.Length);
        return byLength != 0 ? byLength : string.CompareOrdinal(x, y);
    }
}
