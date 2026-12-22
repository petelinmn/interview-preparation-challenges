namespace Tasks.Task66_Semaphore.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 66. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// SemaphoreSlim(max, max) — это счётчик свободных мест. WaitAsync занимает
// место (или ждёт, не блокируя поток), Release возвращает.
//
// Главное правило: Release вызывается ТОЛЬКО если WaitAsync завершился
// успешно. Поэтому WaitAsync стоит ДО try, а Release — в finally этого try.
// Если WaitAsync отменили, место не было занято, и освобождать нечего.
// Если бы Release оказался в finally, охватывающем и WaitAsync, каждая
// отменённая очередь добавляла бы лишнее место, и лимит тихо рос бы.
//
// Release должен быть в finally: иначе исключение в work «потеряет» место
// навсегда, и после max падений шлюз перестанет пускать кого-либо.
//
// Счётчик Running ведём через Interlocked: он читается без блокировок
// из других потоков.
// ============================================================================

public sealed class ConcurrencyGate
{
    private readonly SemaphoreSlim _semaphore;
    private int _running;

    public ConcurrencyGate(int maxConcurrency)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxConcurrency);
        _semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
    }

    public int Running => Volatile.Read(ref _running);

    public async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        Interlocked.Increment(ref _running);
        try
        {
            return await work().ConfigureAwait(false);
        }
        finally
        {
            Interlocked.Decrement(ref _running);
            _semaphore.Release();
        }
    }
}
