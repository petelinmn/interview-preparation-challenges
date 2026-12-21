namespace Tasks.Task77_Threads.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 77. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Foreground и background. Процесс живёт, пока жив хотя бы один
// foreground-поток. Фоновые (IsBackground = true) при завершении
// остальных просто обрываются. Потоки пула — всегда фоновые, поэтому
// «забытая» работа в Task.Run умирает вместе с процессом. Тот самый
// поток `new Thread(...)` по умолчанию foreground: «зависший» поток не даст
// консольному приложению завершиться.
//
// Необработанное исключение в потоке завершает ВЕСЬ процесс
// (AppDomain.UnhandledException): Thread не имеет Task, куда можно
// «упаковать» ошибку. Поэтому работа потока должна ловить исключения сама и
// передавать их наружу (как в RunCatching). Task.Run этого не требует:
// исключение лежит в Task и вылетит при await.
//
// Ловушка с переменной цикла. В `for (var i...)` переменная ОДНА на весь
// цикл; поток стартует позже и увидел бы уже изменённое значение. Копия
// `var index = i;` внутри тела создаёт новую переменную на каждый
// оборот. (В `foreach` с C# 5 каждая итерация имеет свою переменную, в `for`
// — нет.)
//
// Join блокирует вызывающий поток до завершения. Без Join результаты могли бы
// быть ещё не готовы. Заодно Join даёт «happens-before»: после него все
// записи рабочего потока видны вызывающему, барьер памяти не нужен.
//
// Когда Thread, а не Task.Run: долгие блокирующие задачи (иначе
// голодает пул), особые настройки (размер стека, приоритет, STA для COM/UI),
// барьеры и рандеву, где участники должны жить одновременно (см. задачу 69).
// ============================================================================

public static class ThreadBasics
{
    public static int[] RunWorkers(int count, Func<int, int> work)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        ArgumentNullException.ThrowIfNull(work);

        var results = new int[count];
        var threads = new Thread[count];

        for (var i = 0; i < count; i++)
        {
            var index = i; // своя копия для каждого потока
            threads[i] = new Thread(() => results[index] = work(index));
            threads[i].Start();
        }

        foreach (var thread in threads)
            thread.Join();

        return results;
    }

    public static Thread StartBackground(string name, Action action)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(action);

        var thread = new Thread(() => action())
        {
            IsBackground = true,
            Name = name,
        };
        thread.Start();
        return thread;
    }

    public static Exception? RunCatching(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        Exception? caught = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                caught = ex;
            }
        });

        thread.Start();
        thread.Join();
        return caught;
    }
}
