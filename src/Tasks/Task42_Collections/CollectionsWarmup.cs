namespace Tasks.Task42_Collections;

// ============================================================================
// Задача 42: выбираем коллекцию — Dictionary, HashSet, Queue
// ============================================================================
//
// Ознакомительная задача: когда какая коллекция нужна и какова цена операций.
//
// Требования:
//   1. TopWords(text, n) — n самых частых слов. Слово — непрерывная
//      последовательность букв (char.IsLetter), регистр не важен (результат
//      в нижнем регистре). Порядок: чаще — раньше; при равенстве — по алфавиту
//      (ordinal). n < 0 -> ArgumentOutOfRangeException.
//   2. HasDuplicates(items) — есть ли в последовательности повторы. Должен
//      остановиться на первом повторе.
//   3. CommonElements(a, b) — общие элементы двух массивов без повторов, по
//      возрастанию.
//   4. LastN(items, n) — последние n элементов последовательности в исходном
//      порядке, за один проход и без хранения всей последовательности.
//      n < 0 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какова сложность поиска в List, Dictionary, HashSet, SortedSet?
//   • Что возвращает Dictionary.TryGetValue и чем он лучше ContainsKey + []?
//   • Чем Queue<T> отличается от List<T>.RemoveAt(0)?
//   • Что происходит с Dictionary, если изменять его во время foreach?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task42_"
// ============================================================================

public static class CollectionsWarmup
{
    public static IReadOnlyList<(string Word, int Count)> TopWords(string text, int n) =>
        throw new NotImplementedException();

    public static bool HasDuplicates<T>(IEnumerable<T> items) => throw new NotImplementedException();

    public static IReadOnlyList<int> CommonElements(int[] a, int[] b) => throw new NotImplementedException();

    public static IReadOnlyList<T> LastN<T>(IEnumerable<T> items, int n) => throw new NotImplementedException();
}
