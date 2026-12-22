namespace Tasks.Task93_IteratorValidation;

// ============================================================================
// Задача 93: Проверка аргументов в методах-итераторах
// ============================================================================
//
// Ознакомительная задача: метод с `yield return` НЕ выполняет НИЧЕГО до
// первого MoveNext, в том числе проверку аргументов. Ошибка всплывает далеко
// от места вызова. Решение: «внешний» метод проверяет аргументы сразу и
// вызывает «внутренний» итератор.
//
// Реализуй три метода (собственные аналоги Take/Chunk/Countdown):
//
// 1. Take(source, count) — первые count элементов.
//    • source == null -> ArgumentNullException, count < 0 ->
//      ArgumentOutOfRangeException ВЫБРАСЫВАЮТСЯ СРАЗУ при вызове метода
//      (не при переборе);
//    • перебор ленивый: источник не трогается до первого MoveNext;
//    • после count-го элемента из источника больше НЕ читаем ни одного
//      элемента (источник может быть бесконечным или дорогим).
//
// 2. Chunk(source, size) — части по size элементов (последняя может быть
//    короче). Те же правила проверки (size <= 0 ->
//    ArgumentOutOfRangeException сразу). Каждая часть — отдельный массив.
//
// 3. Countdown(from) — from, from-1, ..., 0. from < 0 ->
//    ArgumentOutOfRangeException сразу.
//
// Подумай, прежде чем писать:
//   • Во что компилятор превращает метод с yield return (конечный автомат)?
//   • Когда выполняется код до первого yield return?
//   • Как в современном C# спрятать итератор: локальная функция или
//     приватный метод?
//   • Что произойдёт, если перебрать одну и ту же последовательность дважды?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task93_"
// ============================================================================

public static class SafeIterators
{
    public static IEnumerable<T> Take<T>(IEnumerable<T> source, int count) => throw new NotImplementedException();

    public static IEnumerable<T[]> Chunk<T>(IEnumerable<T> source, int size) => throw new NotImplementedException();

    public static IEnumerable<int> Countdown(int from) => throw new NotImplementedException();
}
