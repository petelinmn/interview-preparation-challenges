namespace Tasks.Task76_TaskPitfalls.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 76. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// 1. WhenAll и исключения.
//    Task.WhenAll собирает ВСЕ исключения в task.Exception (AggregateException),
//    но `await` на задаче бросает только первое (так сделано ради удобного
//    try/catch). Чтобы увидеть все, нужно сохранить задачу и читать
//    allTask.Exception.InnerExceptions уже после того, как она завершилась.
//    Синхронное исключение внутри фабрики операции вылетит ещё при вызове
//    func(), до всякого Task, поэтому оборачиваем вызов в try/catch и
//    превращаем в Task.FromException: «упала синхронно» и «упала позже»
//    обрабатываются одинаково.
//
// 2. async void.
//    Метод async void не возвращает Task, поэтому исключение некому
//    поймать: оно уходит в SynchronizationContext или в поток пула и
//    обрушивает процесс (в ASP.NET Core и консоли — точно). Допустим async void
//    только для обработчиков событий. Для «выстрелил и забыл» делаем
//    обычный async Task метод с try/catch внутри и игнорируем его Task:
//    `_ = RunAsync()`. Исключение, выброшенное work синхронно, ловится тем же
//    try/catch, потому что вызов work() находится ВНУТРИ async-метода.
//
// 3. .Result против GetAwaiter().GetResult().
//    Обе блокируют поток. Но .Result/.Wait() оборачивают исключение в
//    AggregateException, а GetAwaiter().GetResult() бросает исходное, как и
//    await. Для sync-over-async лучше второй вариант. Но это всё равно
//    запасной вариант: при наличии контекста синхронизации (UI,
//    старый ASP.NET) блокировка ждёт продолжение, которому нужен тот же
//    заблокированный поток, получаем deadlock. Правило: async «до самого
//    верха». Если синхронизация неизбежна, оберните в Task.Run, чтобы
//    уйти с контекста.
// ============================================================================

public static class TaskPitfalls
{
    public static async Task<IReadOnlyList<string>> CollectErrorsAsync(IEnumerable<Func<Task>> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);

        var tasks = operations.Select(Start).ToList();
        var all = Task.WhenAll(tasks);

        try
        {
            await all.ConfigureAwait(false);
        }
        catch
        {
            // нам важны не исключение await, а полный список ниже
        }

        return tasks
            .Where(t => t.IsFaulted)
            .Select(t => t.Exception!.InnerException!.Message)
            .ToList();
    }

    public static void FireAndForget(Func<Task> work, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(work);
        ArgumentNullException.ThrowIfNull(onError);

        _ = RunAsync();

        async Task RunAsync()
        {
            try
            {
                await work().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                onError(ex);
            }
        }
    }

    public static T RunSync<T>(Func<Task<T>> work)
    {
        ArgumentNullException.ThrowIfNull(work);

        return work().GetAwaiter().GetResult();
    }

    private static Task Start(Func<Task> operation)
    {
        try
        {
            return operation();
        }
        catch (Exception ex)
        {
            return Task.FromException(ex);
        }
    }
}
