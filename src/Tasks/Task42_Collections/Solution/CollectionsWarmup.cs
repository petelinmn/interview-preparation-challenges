using System.Text;

namespace Tasks.Task42_Collections.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 42. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Поиск: List — O(n); Dictionary и HashSet — O(1) в среднем (хеш-таблица);
// SortedSet и SortedDictionary — O(log n) и хранят порядок.
//
// HashSet.Add возвращает false, если элемент уже есть: проверка и вставка
// за одну операцию, это и есть поиск дубликатов за O(n).
//
// Queue<T> — кольцевой буфер: Enqueue/Dequeue за O(1). List.RemoveAt(0)
// сдвигает все элементы: O(n).
//
// TryGetValue ищет один раз; "ContainsKey, затем []" — дважды. Для счётчиков
// удобно GetValueOrDefault.
//
// Изменение коллекции во время foreach бросает InvalidOperationException
// (у Dictionary и List есть версия, энумератор её проверяет).
//
// Сортировка: сначала по убыванию счётчика, затем по слову ordinal-сравнением
// (сравнение культурой дало бы другой порядок на разных машинах).
// ============================================================================

public static class CollectionsWarmup
{
    public static IReadOnlyList<(string Word, int Count)> TopWords(string text, int n)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(n);

        var counts = new Dictionary<string, int>();
        var word = new StringBuilder();

        foreach (var c in text)
        {
            if (char.IsLetter(c))
            {
                word.Append(char.ToLowerInvariant(c));
            }
            else
            {
                Flush();
            }
        }

        Flush();

        return counts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Take(n)
            .Select(pair => (Word: pair.Key, Count: pair.Value))
            .ToList();

        void Flush()
        {
            if (word.Length == 0) return;

            var key = word.ToString();
            counts[key] = counts.GetValueOrDefault(key) + 1;
            word.Clear();
        }
    }

    public static bool HasDuplicates<T>(IEnumerable<T> items)
    {
        var seen = new HashSet<T>();
        foreach (var item in items)
        {
            if (!seen.Add(item)) return true;
        }

        return false;
    }

    public static IReadOnlyList<int> CommonElements(int[] a, int[] b)
    {
        var common = new HashSet<int>(a);
        common.IntersectWith(b);
        return common.Order().ToList();
    }

    public static IReadOnlyList<T> LastN<T>(IEnumerable<T> items, int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(n);
        if (n == 0) return [];

        var window = new Queue<T>();
        foreach (var item in items)
        {
            if (window.Count == n) window.Dequeue();
            window.Enqueue(item);
        }

        return window.ToList();
    }
}
