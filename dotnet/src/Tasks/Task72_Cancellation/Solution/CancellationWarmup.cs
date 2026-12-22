namespace Tasks.Task72_Cancellation.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 72. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Отмена в .NET кооперативная: токен только СООБЩАЕТ «пора остановиться»,
// а остановка зависит от самого кода (проверка IsCancellationRequested,
// ThrowIfCancellationRequested, передача токена в Task.Delay и т. д.).
//
// CancellationTokenSource — владелец («пульт»), CancellationToken — копия
// для чтения («лампочка»). Dispose нужен именно для CTS: у него может быть
// внутренний таймер (CancelAfter) и регистрации на связанных токенах;
// без Dispose они остаются в памяти до сбора мусора.
//
// Task.Delay при отмене бросает TaskCanceledException — он НАСЛЕДУЕТ
// OperationCanceledException. Поэтому ловим базовый тип: так перехватятся
// оба варианта.
//
// ct.Register(callback) возвращает CancellationTokenRegistration (struct,
// IDisposable). Dispose снимает регистрацию. Если токен уже отменён, колбэк
// вызывается синхронно внутри Register. Колбэки выполняются СИНХРОННО
// внутри cts.Cancel(): долгий колбэк затормозит отменяющего.
//
// Объединение: CreateLinkedTokenSource(a, b, timeoutToken).
// Для таймаута заводим отдельный CTS: так видно, кто именно виноват. Если
// бы мы сделали linked.CancelAfter(timeout), то по самому токену было бы не
// отличить таймаут от ручной отмены. Правило в проде: после
// OperationCanceledException смотрим, не отменён ли «внешний» токен — если нет,
// значит, это был наш таймаут.
// ============================================================================

public static class CancellationWarmup
{
    public static async Task<int> CountTicksAsync(TimeSpan interval, CancellationToken cancellationToken)
    {
        var ticks = 0;
        try
        {
            while (true)
            {
                await Task.Delay(interval, cancellationToken).ConfigureAwait(false);
                ticks++;
            }
        }
        catch (OperationCanceledException)
        {
            return ticks;
        }
    }

    public static IDisposable OnCancel(CancellationToken cancellationToken, Action callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        return cancellationToken.Register(callback);
    }
}

public sealed class CancellationScope : IDisposable
{
    private readonly CancellationTokenSource _timeout;
    private readonly CancellationTokenSource _linked;

    private CancellationScope(CancellationToken a, CancellationToken b, TimeSpan timeout)
    {
        _timeout = new CancellationTokenSource(timeout);
        _linked = CancellationTokenSource.CreateLinkedTokenSource(a, b, _timeout.Token);
    }

    public static CancellationScope Create(CancellationToken a, CancellationToken b, TimeSpan timeout) =>
        new(a, b, timeout);

    public CancellationToken Token => _linked.Token;

    public bool TimedOut => _timeout.IsCancellationRequested;

    public void Dispose()
    {
        _linked.Dispose();
        _timeout.Dispose();
    }
}
