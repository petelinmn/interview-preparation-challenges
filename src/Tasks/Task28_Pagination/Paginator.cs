namespace Tasks.Task28_Pagination;

// ============================================================================
// Задача 28: постраничное чтение через IAsyncEnumerable
// ============================================================================
//
// Контекст. API отдаёт данные страницами: элементы и курсор следующей
// страницы. Вызывающему удобнее просто писать await foreach по элементам.
//
// Требования:
//   1. Первый запрос — с cursor == null, дальше — с NextCursor предыдущей
//      страницы. NextCursor == null — страниц больше нет.
//   2. Ленивость: следующая страница запрашивается, только когда элементы
//      текущей закончились и потребитель просит ещё. До начала перебора
//      запросов нет.
//   3. Пустая страница с курсором не останавливает перебор.
//   4. Токен из WithCancellation или из аргумента доходит до getPage.
//   5. getPage == null -> ArgumentNullException сразу при вызове ReadAllAsync.
//
// Подумай, прежде чем писать:
//   • Чем IAsyncEnumerable<T> отличается от Task<List<T>>?
//   • Что происходит, если сделать break внутри await foreach?
//   • Когда выполняется код метода с yield?
//   • Зачем атрибут [EnumeratorCancellation]?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task28"
//
// Подсказки, если застрянешь (читай по одной):
//   1. async IAsyncEnumerable<T> с yield return внутри do ... while.
//   2. Для п. 5: обычный метод проверяет аргумент и возвращает приватный
//      итератор.
// ============================================================================

public sealed record Page<T>(IReadOnlyList<T> Items, string? NextCursor);

public static class Paginator
{
    public static IAsyncEnumerable<T> ReadAllAsync<T>(
        Func<string?, CancellationToken, Task<Page<T>>> getPage,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
