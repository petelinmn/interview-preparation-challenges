namespace Tasks.Task31_Linq;

// ============================================================================
// Задача 31: LINQ-разминка
// ============================================================================
//
// Ознакомительная задача: Where, Select, GroupBy, OrderBy, Distinct, ToList.
// Циклы for и foreach для основной логики не нужны.
//
// Требования:
//   1. EvenSquares — квадраты чётных чисел, в исходном порядке.
//   2. LongestWord — самое длинное слово; при равной длине — первое из них;
//      для пустой последовательности null.
//   3. GroupByLength — словарь "длина слова -> слова этой длины" в исходном порядке.
//   4. AverageOfPositive — среднее среди чисел > 0; если таких нет — null.
//   5. DistinctSortedIgnoreCase — слова без повторов (регистр не важен, остаётся
//      первое написание), отсортированные без учёта регистра.
//
// Подумай, прежде чем писать:
//   • Когда на самом деле выполняется запрос LINQ: в Where или в ToList?
//   • Чем First отличается от FirstOrDefault, Single от First?
//   • Чем Average() от пустой последовательности отличается от Max()?
//   • Что делает MaxBy и чем он удобнее OrderByDescending().First()?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task31_"
// ============================================================================

public static class LinqWarmup
{
    public static IReadOnlyList<int> EvenSquares(IEnumerable<int> numbers) =>
        numbers.Where(i => i % 2 == 0).Select(i => i * i).ToList();

    public static string? LongestWord(IEnumerable<string> words)
    {
        if (words == null) throw new ArgumentNullException(nameof(words));
        if (!words.Any()) return null;

        return words.MaxBy(i => i.Length);
    }

    public static Dictionary<int, List<string>> GroupByLength(IEnumerable<string> words)
    {
        
        return words.GroupBy(i => i.Length).ToDictionary(g => g.Key, g => g.ToList());
    }

    public static double? AverageOfPositive(IEnumerable<int> numbers) =>
        numbers.Where(i => i > 0).Average();

    public static IReadOnlyList<string> DistinctSortedIgnoreCase(IEnumerable<string> words) =>
        throw new NotImplementedException();
}
