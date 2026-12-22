namespace Tasks.Task72_Cancellation;

// ============================================================================
// Задача 72: Отмена операций (CancellationToken)
// ============================================================================
//
// Ознакомительная задача: кооперативная отмена, регистрация колбэков,
// объединение токенов и таймаута.
//
// 1. CancellationWarmup.CountTicksAsync(interval, ct)
//    Каждые `interval` увеличивает счётчик (Task.Delay). Когда токен
//    отменён, ПЕРЕСТАЁТ и ВОЗВРАЩАЕТ накопленное число тиков; наружу
//    исключение отмены не выпускает. Токен уже отменён -> 0.
//
// 2. CancellationWarmup.OnCancel(ct, callback)
//    Регистрирует callback, который вызывается при отмене токена. Результат
//    — IDisposable: Dispose снимает регистрацию, и после этого callback при
//    отмене вызываться не должен. Если токен уже отменён, callback
//    вызывается сразу.
//
// 3. CancellationScope.Create(a, b, timeout)
//    Токен Token отменяется, когда: отменён a, ИЛИ отменён b, ИЛИ прошёл
//    timeout (Timeout.InfiniteTimeSpan — без таймаута).
//    TimedOut == true, если сработал именно таймаут.
//    Dispose освобождает внутренние ресурсы.
//
// Подумай, прежде чем писать:
//   • Почему CancellationTokenSource нужно Dispose, а CancellationToken — нет?
//   • Что бросает Task.Delay при отмене: OperationCanceledException или
//     TaskCanceledException? Как перехватить оба?
//   • Что происходит с колбэком, который долго работает, внутри Cancel()?
//   • Как отличить «отменил пользователь» от «истёк таймаут»?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task72_"
// ============================================================================

public static class CancellationWarmup
{
    public static Task<int> CountTicksAsync(TimeSpan interval, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public static IDisposable OnCancel(CancellationToken cancellationToken, Action callback) =>
        throw new NotImplementedException();
}

public sealed class CancellationScope : IDisposable
{
    public static CancellationScope Create(CancellationToken a, CancellationToken b, TimeSpan timeout) =>
        throw new NotImplementedException();

    public CancellationToken Token => throw new NotImplementedException();

    public bool TimedOut => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
