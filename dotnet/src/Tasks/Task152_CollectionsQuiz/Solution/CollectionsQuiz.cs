namespace Tasks.Task152_CollectionsQuiz.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 152. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
//   1. false — SortedSet не хранит дубликаты, Add возвращает false (без исключения).
//   2. true  — Add у словарей (в том числе SortedDictionary) бросает
//      ArgumentException при дубликате ключа; индексатор dict[k] = v заменил бы.
//   3. true  — индексатор set-ом добавляет отсутствующий ключ (как у Dictionary).
//   4. true  — ключи сравнивает компаратор, а не Equals: "a" и "A" совпадают.
//   5. true  — изменение структуры во время перечисления делает
//      перечислитель недействительным (у SortedDictionary — всегда).
//   6. true  — RemoveAt сдвигает хвост: после удаления "b" индекс 1 занимает "c".
//   7. false — SortedList держит ключи отсортированными: Keys[0] == 3.
//   8. false — представление «живое»: оно видит новые элементы из диапазона
//      (теперь в нём 2 и 3), поэтому Count == 2, а не 1.
// ============================================================================

public static class CollectionsQuiz
{
    public static bool[] Actual()
    {
        var set = new SortedSet<int> { 1 };
        var q1 = set.Add(1);

        var dict = new SortedDictionary<int, string> { [1] = "a" };
        bool q2;
        try
        {
            dict.Add(1, "b");
            q2 = false;
        }
        catch (ArgumentException)
        {
            q2 = true;
        }

        var list = new SortedList<int, string>();
        list[5] = "x";
        var q3 = list.Count == 1;

        var ci = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["a"] = 1 };
        var q4 = ci.ContainsKey("A");

        var enumerated = new SortedDictionary<int, int> { [1] = 1, [2] = 2 };
        bool q5;
        try
        {
            foreach (var _ in enumerated)
                enumerated[100] = 0;
            q5 = false;
        }
        catch (InvalidOperationException)
        {
            q5 = true;
        }

        var ordered = new OrderedDictionary<string, int> { ["a"] = 1, ["b"] = 2, ["c"] = 3 };
        ordered.Remove("b");
        var q6 = ordered.GetAt(1).Key == "c";

        var byKey = new SortedList<int, string> { [5] = "e", [3] = "c", [9] = "i" };
        var q7 = byKey.Keys[0] == 5;

        var source = new SortedSet<int> { 2, 5 };
        var view = source.GetViewBetween(2, 4);
        source.Add(3);
        var q8 = view.Count == 1;

        return [q1, q2, q3, q4, q5, q6, q7, q8];
    }

    public static bool[] Expected() => [false, true, true, true, true, true, false, false];
}
