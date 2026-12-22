namespace Tasks.Task92_AsyncDisposable.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 92. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// IAsyncDisposable (C# 8) нужен, когда освобождение требует асинхронной
// работы: сбросить буфер в поток, отправить прощальное сообщение, закрыть
// соединение. DisposeAsync возвращает ValueTask (не Task), чтобы не
// аллоцировать, если всё уже завершено синхронно.
//
// `await using var c = new AsyncConnection(...)` раскрывается в
// try { ... } finally { await c.DisposeAsync(); } — как using, но с await,
// поэтому закрытие выполняется и при исключении.
//
// Идемпотентность: DisposeAsync может быть вызван повторно (например,
// из `await using` и вручную). Флаг _disposed защищает от двойного
// закрытия. Для потокобезопасности достаточно Interlocked.Exchange.
//
// await foreach и досрочный выход: компилятор оборачивает перебор в
// try/finally и вызывает DisposeAsync у асинхронного перечислителя, даже
// при break, return или исключении. Для асинхронного итератора
// (метод с `async IAsyncEnumerable<T>` и `yield return`) это означает:
// блок finally внутри итератора ВЫПОЛНИТСЯ при break у потребителя. Этим
// пользуются, чтобы закрывать файлы и курсоры БД после частичного чтения.
//
// Если у типа есть и Dispose, и DisposeAsync, оба должны делать одно и то же.
// Синхронный путь для «асинхронного» ресурса обычно блокирует поток
// (sync-over-async), так что лучше вообще не предлагать его.
//
// ConfigureAwait(false) в библиотечном коде: нам не нужен исходный контекст.
// ============================================================================

public sealed class AsyncConnection(List<string> log) : IAsyncDisposable
{
    private int _disposed;

    public Task OpenAsync()
    {
        log.Add("open");
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1) return;

        log.Add("flush");
        await Task.Yield();
        log.Add("close");
    }
}

public static class AsyncResources
{
    public static async Task<T> WithConnectionAsync<T>(List<string> log, Func<AsyncConnection, Task<T>> work)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(work);

        await using var connection = new AsyncConnection(log);
        await connection.OpenAsync().ConfigureAwait(false);
        return await work(connection).ConfigureAwait(false);
    }

    public static async Task<int> SumFirstAsync(IAsyncEnumerable<int> source, int count)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (count <= 0) return 0;

        var sum = 0;
        var taken = 0;
        await foreach (var item in source.ConfigureAwait(false))
        {
            sum += item;
            if (++taken == count) break;
        }

        return sum;
    }
}
