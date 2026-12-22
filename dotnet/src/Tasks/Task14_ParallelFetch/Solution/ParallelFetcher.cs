namespace Tasks.Task14_ParallelFetch.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 14. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// await в цикле запускает следующую загрузку только после предыдущей: общее
// время — сумма. Если сначала запустить все задачи, а потом ждать их вместе,
// общее время — максимум.
//
// await Task.WhenAll при нескольких ошибках бросает только первую (остальные
// лежат в task.Exception). Поэтому ошибки перехватываются внутри задачи
// каждого адреса, и WhenAll их вообще не видит.
//
// Ленивый Select при каждом перечислении запускает задачи ЗАНОВО. ToArray()
// фиксирует набор задач: запуск происходит ровно один раз.
//
// FetchOneAsync объявлен async, поэтому даже синхронное исключение из fetch
// попадает в try/catch, а не вылетает из Select.
//
// Ограничение параллелизма (чтобы не открыть 10 000 соединений разом) — это
// уже задача 4.
// ============================================================================

public sealed record FetchResult(string Url, string? Content, Exception? Error)
{
    public bool IsSuccess => Error is null;
}

public static class ParallelFetcher
{
    public static async Task<IReadOnlyList<FetchResult>> FetchAllAsync(
        IEnumerable<string> urls,
        Func<string, CancellationToken, Task<string>> fetch,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(urls);
        ArgumentNullException.ThrowIfNull(fetch);
        cancellationToken.ThrowIfCancellationRequested();

        var tasks = urls.Select(url => FetchOneAsync(url, fetch, cancellationToken)).ToArray();
        var results = await Task.WhenAll(tasks);

        cancellationToken.ThrowIfCancellationRequested();
        return results;
    }

    private static async Task<FetchResult> FetchOneAsync(
        string url,
        Func<string, CancellationToken, Task<string>> fetch,
        CancellationToken cancellationToken)
    {
        try
        {
            return new FetchResult(url, await fetch(url, cancellationToken), null);
        }
        catch (Exception e) when (!(e is OperationCanceledException && cancellationToken.IsCancellationRequested))
        {
            return new FetchResult(url, null, e);
        }
    }
}
