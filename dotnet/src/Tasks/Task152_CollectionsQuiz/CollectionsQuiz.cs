namespace Tasks.Task152_CollectionsQuiz;

// ============================================================================
// Задача 152: викторина «упорядоченные коллекции»
// ============================================================================
//
// Ознакомительная задача: ответь на 8 вопросов, НЕ запуская код. Метод
// Actual() выполняет проверки по-настоящему, а Expected() должен вернуть
// твои предсказания (true/false) в том же порядке. Тест их сравнивает.
//
//   1. SortedSet<int>.Add(1) для уже имеющегося 1 возвращает true?
//   2. SortedDictionary.Add(ключ) с уже имеющимся ключом бросает исключение?
//   3. SortedList: присваивание list[5] = "x" для отсутствующего ключа
//      добавляет запись?
//   4. SortedDictionary<string, int>(OrdinalIgnoreCase) с ключом "a":
//      ContainsKey("A") даёт true?
//   5. Добавление в SortedDictionary внутри foreach по нему бросает
//      InvalidOperationException?
//   6. OrderedDictionary<string,int> из a, b, c: после Remove("b")
//      GetAt(1).Key равен "c"?
//   7. SortedList<int,string>, куда вставили 5, 3, 9: Keys[0] равен 5
//      (порядку вставки)?
//   8. Представление SortedSet.GetViewBetween(2, 4) НЕ отражает элементы,
//      добавленные в исходное множество после его создания?
//
// Подумай, прежде чем отвечать:
//   • Какие из этих коллекций сортируют по ключу, а какие помнят порядок вставки?
//   • Где «дубликат» — это ошибка (Add), а где молчаливый false или замена?
//   • Что такое «живое представление» (view)?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task152_"
// ============================================================================

public static class CollectionsQuiz
{
    // Реальные результаты. Их менять не нужно.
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

    // TODO: верни свои предсказания, по одному на вопрос.
    public static bool[] Expected() => throw new NotImplementedException();
}
