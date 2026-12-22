namespace Tasks.Task9_KeyedLock.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 9. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Структура: Dictionary<TKey, Entry>, где Entry = SemaphoreSlim(1, 1)
// + RefCount ("сколько вызывающих сейчас держат или ждут этот ключ").
// Словарь и RefCount меняются только под одним обычным lock'ом _sync —
// это короткие операции без await. Ожидание семафора — вне lock'а.
//
// Жизненный цикл записи:
//   LockAsync : под _sync найти/создать Entry, RefCount++ -> вне _sync WaitAsync;
//   Dispose   : Release семафора -> под _sync RefCount--, если 0 — удалить Entry;
//   отмена    : WaitAsync бросил OCE -> под _sync RefCount-- (как в Dispose,
//               но без Release: семафор мы не захватывали).
//
// Почему нельзя просто ConcurrentDictionary.GetOrAdd(key, new SemaphoreSlim(1,1)):
//   семафоры никогда не удаляются (требование 4). А если удалять их
//   после Release без счётчика, получается гонка: поток A достал семафор
//   из словаря, поток B его отпустил и удалил, поток C создал НОВЫЙ семафор
//   для того же ключа — и A с C одновременно оказываются в критической
//   секции. Счётчик под общим lock'ом это исключает: запись удаляется,
//   только когда на неё гарантированно никто не ссылается.
//
// Почему Monitor/lock вообще не подходит для асинхронного кода:
//   Monitor привязан к потоку, а после await код может продолжиться на
//   другом потоке — Exit с чужого потока бросит SynchronizationLockException.
//   (Поэтому компилятор и запрещает await внутри lock.)
//
// Реентерабельность: SemaphoreSlim её не поддерживает. Повторный LockAsync
// по тому же ключу внутри критической секции будет ждать сам себя вечно.
// Асинхронная реентерабельность (через AsyncLocal) возможна, но сложна
// и обычно считается плохой идеей.
//
// Несколько экземпляров сервиса: это in-process lock, он защищает только
// внутри одного процесса. Для нескольких инстансов — блокировка в БД
// (SELECT ... FOR UPDATE, оптимистичная версия строки) или Redis-lock.
// ============================================================================

public sealed class KeyedAsyncLock<TKey> where TKey : notnull
{
    private sealed class Entry
    {
        public readonly SemaphoreSlim Semaphore = new(1, 1);
        public int RefCount; // меняется только под _sync
    }

    private readonly Dictionary<TKey, Entry> _entries = new();
    private readonly Lock _sync = new();

    public int ActiveKeyCount
    {
        get { lock (_sync) return _entries.Count; }
    }

    public Task<IDisposable> LockAsync(TKey key, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IDisposable>(cancellationToken);

        Entry entry;
        lock (_sync)
        {
            if (!_entries.TryGetValue(key, out entry!))
            {
                entry = new Entry();
                _entries.Add(key, entry);
            }
            entry.RefCount++;
        }

        return AcquireAsync(key, entry, cancellationToken);
    }

    private async Task<IDisposable> AcquireAsync(TKey key, Entry entry, CancellationToken cancellationToken)
    {
        try
        {
            await entry.Semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Не дождались (отмена) — блокировку не держим, но счётчик откатить надо
            ReleaseReference(key, entry);
            throw;
        }

        return new Releaser(this, key, entry);
    }

    private void ReleaseReference(TKey key, Entry entry)
    {
        lock (_sync)
        {
            if (--entry.RefCount == 0)
            {
                _entries.Remove(key);
                entry.Semaphore.Dispose(); // никто больше не держит ссылку на него
            }
        }
    }

    private sealed class Releaser(KeyedAsyncLock<TKey> owner, TKey key, Entry entry) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            // Повторный Dispose не должен отпустить чужую блокировку
            if (Interlocked.Exchange(ref _disposed, 1) == 1)
                return;

            // Сначала Release (будим следующего ждущего), потом уменьшаем счётчик.
            // Пока мы не уменьшили RefCount, он >= 1, и запись с семафором не удалят.
            entry.Semaphore.Release();
            owner.ReleaseReference(key, entry);
        }
    }
}
