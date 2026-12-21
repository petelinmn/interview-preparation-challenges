using System.Collections.Concurrent;

namespace Tasks.Task68_Countdown.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 68. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// CountdownEvent(n) — счётчик. Каждая работа в конце вызывает Signal()
// (счётчик уменьшается), а Wait() возвращается, когда счётчик дошёл до нуля.
// Это классический «fork-join» без задач: n потоков и один ожидающий.
//
// Signal обязан стоять в finally: если действие бросило исключение, а
// Signal не вызвали, счётчик никогда не дойдёт до нуля, и Wait зависнет
// навсегда. Исключения нельзя выпускать из рабочего потока ThreadPool
// необработанными — они обрушат весь процесс. Поэтому ловим и складываем
// в потокобезопасную очередь, а бросаем уже в вызывающем потоке.
//
// Нюанс с таймаутом: если по таймауту сделать Dispose, а фоновое действие
// потом вызовет Signal, получим ObjectDisposedException в потоке пула, то
// есть падение процесса. Поэтому в TryRunAll событие не освобождаем. Это
// безопасно: пока никто не брал WaitHandle, CountdownEvent не держит
// ресурсов ОС, и его соберёт GC. В RunAll все работы заведомо завершены
// к моменту Dispose, там using уместен.
//
// Task.WhenAll делает то же самое проще, когда у вас уже есть Task. Событие
// удобно, когда работа «приходит» из мест, где Task нет (потоки, колбэки,
// COM, динамически добавляемые участники через AddCount).
// ============================================================================

public static class ForkJoin
{
    public static void RunAll(IReadOnlyList<Action> actions)
    {
        Validate(actions);
        if (actions.Count == 0) return;

        using var done = new CountdownEvent(actions.Count);
        var errors = Start(actions, done);

        done.Wait();
        ThrowIfAny(errors);
    }

    public static bool TryRunAll(IReadOnlyList<Action> actions, TimeSpan timeout)
    {
        Validate(actions);
        if (actions.Count == 0) return true;

        var done = new CountdownEvent(actions.Count); // намеренно без Dispose, см. выше
        var errors = Start(actions, done);

        if (!done.Wait(timeout)) return false;

        ThrowIfAny(errors);
        return true;
    }

    private static ConcurrentQueue<Exception> Start(IReadOnlyList<Action> actions, CountdownEvent done)
    {
        var errors = new ConcurrentQueue<Exception>();

        foreach (var action in actions)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    errors.Enqueue(ex);
                }
                finally
                {
                    done.Signal();
                }
            });
        }

        return errors;
    }

    private static void ThrowIfAny(ConcurrentQueue<Exception> errors)
    {
        if (!errors.IsEmpty)
            throw new AggregateException(errors);
    }

    private static void Validate(IReadOnlyList<Action> actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        foreach (var action in actions)
            ArgumentNullException.ThrowIfNull(action);
    }
}
