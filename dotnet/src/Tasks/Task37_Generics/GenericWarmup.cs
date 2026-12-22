namespace Tasks.Task37_Generics;

// ============================================================================
// Задача 37: обобщения (generics)
// ============================================================================
//
// Ознакомительная задача: обобщённые методы и типы, ограничения (where),
// вывод типов.
//
// Требования:
//   1. MaxOf<T>(items) — наибольший элемент; T должен уметь сравниваться
//      (ограничение IComparable<T>). Пустая последовательность ->
//      InvalidOperationException.
//   2. IndexOfFirst<T>(items, predicate) — индекс первого подходящего
//      элемента или -1.
//   3. CountBy<T, TKey>(items, keySelector) — словарь "ключ -> сколько
//      элементов дали этот ключ".
//   4. Pair<TFirst, TSecond> — запись из двух значений; Swapped() возвращает
//      Pair<TSecond, TFirst> с переставленными значениями. (Тип уже объявлен;
//      нужно написать Swapped.)
//
// Подумай, прежде чем писать:
//   • Почему "T a, T b: a > b" не компилируется без ограничения?
//   • Чем where T : class отличается от where T : struct и where T : notnull?
//   • Чем List<int> отличается от ArrayList по скорости и безопасности?
//   • Почему компилятор сам выводит T в "MaxOf(new[] { 1, 2 })"?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task37_"
// ============================================================================

public sealed record Pair<TFirst, TSecond>(TFirst First, TSecond Second)
{
    public Pair<TSecond, TFirst> Swapped() => throw new NotImplementedException();
}

public static class GenericWarmup
{
    public static T MaxOf<T>(IEnumerable<T> items) where T : IComparable<T> =>
        throw new NotImplementedException();

    public static int IndexOfFirst<T>(IEnumerable<T> items, Func<T, bool> predicate) =>
        throw new NotImplementedException();

    public static Dictionary<TKey, int> CountBy<T, TKey>(IEnumerable<T> items, Func<T, TKey> keySelector)
        where TKey : notnull =>
        throw new NotImplementedException();
}
