namespace Tasks.Task73_Lazy.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 73. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// LazyThreadSafetyMode:
//
//   ExecutionAndPublication (режим по умолчанию у new Lazy<T>(factory))
//     Внутри lock: factory идёт только в одном потоке, остальные ждут.
//     Исключение КЭШИРУЕТСЯ: factory больше не вызывается, а Value каждый
//     раз бросает одно и то же исключение. Плюс: factory выполняется ровно
//     один раз. Минус: после временного сбоя («сеть моргнула») объект
//     «отравлен» навсегда.
//
//   PublicationOnly
//     Без блокировки: несколько потоков могут одновременно вызвать factory,
//     но «победит» первое завершившееся значение, остальные результаты
//     выбрасываются (поэтому factory должна быть без побочных эффектов, а
//     значения не должны быть IDisposable, которые никто не закроет).
//     Исключения НЕ кэшируются: следующий Value вызовет factory снова.
//
//   None
//     Никакой синхронизации: только для кода, который заведомо вызывается из
//     одного потока.
//
// Для сценария «один раз и навсегда, но можно повторить после сбоя» в
// продакшене нередко пишут свой вариант: lock + проверка, или AsyncLazy
// со сбросом при ошибке (см. задачу 7).
//
// Важно: Lazy<T> с lambda, захватывающей `this`, сохраняет объект живым
// до первого обращения. А ещё Lazy<T>.Value внутри factory (рекурсивно)
// бросает InvalidOperationException.
// ============================================================================

public static class LazyInit
{
    public static Lazy<T> CreateCached<T>(Func<T> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return new Lazy<T>(factory, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public static Lazy<T> CreateRetrying<T>(Func<T> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return new Lazy<T>(factory, LazyThreadSafetyMode.PublicationOnly);
    }
}
