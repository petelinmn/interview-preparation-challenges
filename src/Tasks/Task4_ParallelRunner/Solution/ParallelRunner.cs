using System.Runtime.ExceptionServices;

namespace Tasks.Task4_ParallelRunner.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 4. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Подход: N "воркеров". Каждый в цикле берёт следующий элемент из общего
// перечислителя (под lock'ом — IEnumerator не потокобезопасен), выполняет
// body и берёт следующий. Так автоматически получаются:
//   • ограничение: одновременно работает не больше N воркеров;
//   • скользящее окно: освободившийся воркер сразу берёт новый элемент;
//   • ленивость: элемент берётся из source, только когда воркер свободен.
//
// Порядок результатов: в момент взятия элемента воркер получает его индекс
// и резервирует ячейку в List (размер source заранее неизвестен). Запись
// результата — тоже под lock'ом: List может перевыделить массив при Add.
//
// Ошибки: первое исключение запоминаем, отменяем общий CTS (body видят
// отмену, воркеры перестают брать элементы), дожидаемся ВСЕХ воркеров
// и бросаем через ExceptionDispatchInfo — исходный тип и стек-трейс.
// (await Task.WhenAll бросил бы только первое, но "первое" там — по порядку
// задач в массиве, а не по времени, поэтому запоминаем сами.)
//
// Альтернатива — SemaphoreSlim(N) + задача на каждый элемент:
//   foreach (item) { await sem.WaitAsync(ct); tasks.Add(Run(item)); }
//   Минус: хранит задачи на все элементы (память O(n)), а при ошибке
//   цикл надо прерывать отдельно. Плюс: проще объяснить.
//
// Почему не Parallel.ForEach(items, async x => ...): лямбда становится
// async void — ForEach не ждёт задач, исключения роняют процесс.
// В .NET 6+ правильный готовый инструмент — Parallel.ForEachAsync.
// ============================================================================

public static class ParallelRunner
{
    public static Task<TResult[]> RunAsync<TSource, TResult>(
        IEnumerable<TSource> source,
        Func<TSource, CancellationToken, Task<TResult>> body,
        int maxDegreeOfParallelism,
        CancellationToken cancellationToken = default)
    {
        // Проверки аргументов — синхронно, до начала асинхронной части
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(body);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDegreeOfParallelism);

        return RunCoreAsync(source, body, maxDegreeOfParallelism, cancellationToken);
    }

    private static async Task<TResult[]> RunCoreAsync<TSource, TResult>(
        IEnumerable<TSource> source,
        Func<TSource, CancellationToken, Task<TResult>> body,
        int maxDegreeOfParallelism,
        CancellationToken cancellationToken)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var enumerator = source.GetEnumerator();

        var sync = new Lock();
        var results = new List<TResult>();
        Exception? firstError = null;

        async Task WorkerAsync()
        {
            // Уходим с вызывающего потока: иначе первый воркер с синхронным body
            // прошёл бы весь source, пока остальные даже не созданы.
            await Task.Yield();

            while (true)
            {
                TSource item;
                int index;

                lock (sync)
                {
                    if (cts.IsCancellationRequested || !enumerator.MoveNext())
                        return;

                    item = enumerator.Current;
                    index = results.Count;
                    results.Add(default!);
                }

                try
                {
                    // body внутри try: так ловится и синхронный throw до возврата Task
                    var result = await body(item, cts.Token).ConfigureAwait(false);
                    lock (sync)
                        results[index] = result;
                }
                catch (Exception ex)
                {
                    lock (sync)
                        firstError ??= ex;
                    cts.Cancel();
                    return;
                }
            }
        }

        var workers = new Task[maxDegreeOfParallelism];
        for (var i = 0; i < workers.Length; i++)
            workers[i] = WorkerAsync();

        // Воркеры сами исключений не бросают — WhenAll просто ждёт, пока все остановятся
        await Task.WhenAll(workers).ConfigureAwait(false);

        // Настоящая ошибка body важнее отмены, которую она же и вызвала
        if (firstError is not null and not OperationCanceledException)
            ExceptionDispatchInfo.Throw(firstError);

        cancellationToken.ThrowIfCancellationRequested();

        if (firstError is not null)
            ExceptionDispatchInfo.Throw(firstError); // body сам бросил OCE

        return results.ToArray();
    }
}
