namespace Tasks.Task38_Iterators;

// ============================================================================
// Задача 38: yield return и ленивые последовательности
// ============================================================================
//
// Ознакомительная задача: итераторы, отложенное выполнение, бесконечные
// последовательности, проверка аргументов в итераторе.
//
// Требования:
//   1. Fibonacci() — бесконечная последовательность 0, 1, 1, 2, 3, 5, ...
//   2. EveryNth(source, n) — каждый n-й элемент (n-й, 2n-й, ...).
//      n < 1 -> ArgumentOutOfRangeException СРАЗУ при вызове метода.
//   3. MyWhere(source, predicate) — собственный Where: ленивый, предикат
//      вызывается один раз на элемент и только при переборе.
//      null-аргументы -> ArgumentNullException СРАЗУ при вызове.
//   4. Все три работают с бесконечными источниками.
//
// Подумай, прежде чем писать:
//   • Во что компилятор превращает метод с yield return?
//   • Когда выполняется код метода-итератора: при вызове или при MoveNext?
//   • Почему проверку аргументов обычно выносят в отдельный метод?
//   • Что произойдёт при двух foreach по одному и тому же IEnumerable?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task38_"
//
// Подсказка: для п. 2 и 3 нужен обычный метод, который проверяет аргументы
// и возвращает результат приватного итератора.
// ============================================================================

public static class Sequences
{
    public static IEnumerable<long> Fibonacci() => throw new NotImplementedException();

    public static IEnumerable<T> EveryNth<T>(IEnumerable<T> source, int n) => throw new NotImplementedException();

    public static IEnumerable<T> MyWhere<T>(IEnumerable<T> source, Func<T, bool> predicate) =>
        throw new NotImplementedException();
}
