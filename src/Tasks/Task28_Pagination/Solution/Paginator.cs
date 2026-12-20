using System.Runtime.CompilerServices;

namespace Tasks.Task28_Pagination.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 28. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Task<List<T>> сначала загружает всё. IAsyncEnumerable<T> отдаёт элементы по
// мере загрузки; после break следующие страницы не запрашиваются.
//
// Код итератора выполняется не при вызове метода, а при первом MoveNextAsync.
// Поэтому проверка аргумента вынесена в обычный метод, иначе исключение
// прилетело бы только в await foreach.
//
// [EnumeratorCancellation] направляет токен из WithCancellation в параметр
// итератора.
// ============================================================================

public sealed record Page<T>(IReadOnlyList<T> Items, string? NextCursor);

public static class Paginator
{
    public static IAsyncEnumerable<T> ReadAllAsync<T>(
        Func<string?, CancellationToken, Task<Page<T>>> getPage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(getPage);
        return Iterate(getPage, cancellationToken);
    }

    private static async IAsyncEnumerable<T> Iterate<T>(
        Func<string?, CancellationToken, Task<Page<T>>> getPage,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? cursor = null;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await getPage(cursor, cancellationToken);

            foreach (var item in page.Items)
                yield return item;

            cursor = page.NextCursor;
        }
        while (cursor is not null);
    }
}
