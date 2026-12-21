namespace Tasks.Task31_Linq.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 31. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Запрос LINQ ленив: Where/Select только описывают его. Реально он выполняется
// при переборе (foreach) или в ToList/ToArray/Count/Sum и подобных.
//
// MaxBy возвращает первый элемент с максимальным ключом и null для пустой
// последовательности ссылочного типа. OrderByDescending().First() сортирует
// всё (O(n log n)) и падает на пустой.
//
// Average() от пустой последовательности int бросает InvalidOperationException,
// поэтому "нет положительных" проверяем сами.
// ============================================================================

public static class LinqWarmup
{
    public static IReadOnlyList<int> EvenSquares(IEnumerable<int> numbers) =>
        numbers.Where(n => n % 2 == 0).Select(n => n * n).ToList();

    public static string? LongestWord(IEnumerable<string> words) =>
        words.MaxBy(w => w.Length);

    public static Dictionary<int, List<string>> GroupByLength(IEnumerable<string> words) =>
        words.GroupBy(w => w.Length).ToDictionary(g => g.Key, g => g.ToList());

    public static double? AverageOfPositive(IEnumerable<int> numbers)
    {
        var positives = numbers.Where(n => n > 0).ToList();
        return positives.Count == 0 ? null : positives.Average();
    }

    public static IReadOnlyList<string> DistinctSortedIgnoreCase(IEnumerable<string> words) =>
        words.Distinct(StringComparer.OrdinalIgnoreCase)
             .OrderBy(w => w, StringComparer.OrdinalIgnoreCase)
             .ToList();
}
