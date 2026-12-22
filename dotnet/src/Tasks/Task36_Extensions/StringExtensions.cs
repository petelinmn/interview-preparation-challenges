namespace Tasks.Task36_Extensions;

// ============================================================================
// Задача 36: extension-методы
// ============================================================================
//
// Ознакомительная задача: static class, "this" у первого параметра,
// значение параметра по умолчанию, ленивая последовательность.
//
// Требования:
//   1. "text".Truncate(maxLength, suffix = "...") — если строка не длиннее
//      maxLength, возвращается как есть; иначе обрезается так, что вместе
//      с suffix её длина ровно maxLength. maxLength < suffix.Length ->
//      ArgumentOutOfRangeException.
//        "Hello, world".Truncate(8) -> "Hello..."
//   2. "text".ToSlug() — для URL: буквы и цифры в нижнем регистре, любые
//      группы других символов превращаются в один "-", по краям "-" нет.
//        "Hello,  World!" -> "hello-world"
//   3. "text".ContainsIgnoreCase(part) — вхождение без учёта регистра.
//   4. source.Batches(size) — разбивает последовательность на списки по size
//      элементов (последний может быть короче). Ленивая: исходная
//      последовательность не перебирается, пока не начат перебор результата.
//      size < 1 -> ArgumentOutOfRangeException сразу при вызове.
//   5. null-аргументы -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Что на самом деле компилирует "x.Truncate(5)"?
//   • Может ли extension-метод получить доступ к private-членам типа?
//   • Что произойдёт, если у типа появится метод с тем же именем?
//   • Почему такие методы удобно использовать на null-значениях?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task36_"
// ============================================================================

public static class StringExtensions
{
    public static string Truncate(this string text, int maxLength, string suffix = "...") =>
        throw new NotImplementedException();

    public static string ToSlug(this string text) => throw new NotImplementedException();

    public static bool ContainsIgnoreCase(this string text, string part) => throw new NotImplementedException();
}

public static class EnumerableExtensions
{
    public static IEnumerable<IReadOnlyList<T>> Batches<T>(this IEnumerable<T> source, int size) =>
        throw new NotImplementedException();
}
