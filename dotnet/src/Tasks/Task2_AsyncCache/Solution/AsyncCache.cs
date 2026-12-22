using System.Collections.Concurrent;

namespace Tasks.Task2_AsyncCache.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 2. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Ответы на вопросы из условия:
//
// • Почему нельзя lock?
//   Внутри lock нельзя await (компилятор запретит), а держать lock на всё
//   время работы фабрики (500 мс) — значит сериализовать ВСЕ ключи
//   (нарушение требования 3) и получить deadlock при вложенном вызове
//   кэша из фабрики (требование 9). SemaphoreSlim на ключ — работает,
//   но его надо где-то хранить, создавать и удалять, что не проще.
//
// • Что хранить в словаре?
//   Не значение, а ЗАДАЧУ (Task<TValue>), которая это значение даст.
//   Первый вызов кладёт в словарь незавершённую задачу и запускает фабрику,
//   все последующие просто ждут ту же задачу. Это и есть защита от stampede.
//   Задачу создаём сами через TaskCompletionSource, а не кладём Task фабрики:
//   так мы контролируем момент завершения (успеваем выставить время
//   протухания и удалить запись при ошибке ДО того, как ожидающие проснутся).
//
// • Где держать время протухания и как атомарно заменить протухшую запись?
//   В самой записи (Entry), выставляется при успешном завершении фабрики.
//   Замена — через ConcurrentDictionary.TryUpdate(key, new, old):
//   compare-and-swap по ссылке на старую запись. Из 1000 потоков, увидевших
//   протухшую запись, TryUpdate выиграет ровно один — только он запустит
//   фабрику. Проигравшие идут на следующий круг и видят свежую запись.
//
// Почему не ConcurrentDictionary.GetOrAdd(key, k => factory(k))?
//   GetOrAdd НЕ гарантирует единственный вызов valueFactory при гонке.
//   Классический обход — GetOrAdd(key, new Lazy<Task<T>>(...)), но с TTL,
//   удалением при ошибке и TryUpdate явный цикл ниже понятнее.
//
// Ошибка фабрики: запись удаляется из словаря ДО завершения задачи
// (TryRemove по паре key+entry, чтобы не удалить чужую, более новую запись).
// Иначе вызов, пришедший сразу после ошибки, мог бы получить ту же ошибку.
//
// Отмена вызывающего: ждём общую задачу через WaitAsync(ct) — отменяется
// только ожидание конкретного вызывающего, а фабрика (которой мы токен
// специально НЕ передаём) продолжает работать для остальных.
//
// Что можно улучшить (на собеседовании хорошо упомянуть):
//   • протухшие записи не удаляются, пока к ним не обратятся — нужна
//     периодическая чистка или ограничение размера (LRU из задачи 1);
//   • stale-while-revalidate: отдавать старое значение, пока идёт обновление;
//   • в продакшене — HybridCache (.NET 9), который делает всё это из коробки.
// ============================================================================

public sealed class AsyncCache<TKey, TValue> where TKey : notnull
{
    private sealed class Entry
    {
        public readonly TaskCompletionSource<TValue> Tcs =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Timestamp получения значения. Пишется до Tcs.SetResult, читается после
        // проверки IsCompletedSuccessfully — завершение TCS даёт барьер памяти.
        public long CompletedAt;
    }

    private readonly ConcurrentDictionary<TKey, Entry> _entries = new();
    private readonly TimeSpan _ttl;
    private readonly TimeProvider _time;

    public AsyncCache(TimeSpan ttl, TimeProvider? timeProvider = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(ttl, TimeSpan.Zero);

        _ttl = ttl;
        _time = timeProvider ?? TimeProvider.System;
    }

    public Task<TValue> GetOrAddAsync(
        TKey key,
        Func<TKey, Task<TValue>> factory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factory);

        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<TValue>(cancellationToken);

        while (true)
        {
            if (_entries.TryGetValue(key, out var existing))
            {
                // Фабрика ещё работает или значение свежее -> ждём / отдаём его
                if (!IsExpired(existing))
                    return existing.Tcs.Task.WaitAsync(cancellationToken);

                // Протухло -> пытаемся атомарно заменить. Выигрывает ровно один поток.
                var replacement = new Entry();
                if (_entries.TryUpdate(key, replacement, existing))
                    return Start(key, replacement, factory, cancellationToken);
            }
            else
            {
                var created = new Entry();
                if (_entries.TryAdd(key, created))
                    return Start(key, created, factory, cancellationToken);
            }

            // Проиграли гонку — кто-то другой поменял запись. Пробуем снова.
        }
    }

    public bool TryRemove(TKey key) => _entries.TryRemove(key, out _);

    // ---------------------------------------------------------------- внутреннее

    private bool IsExpired(Entry entry)
    {
        // Незавершённая запись не протухает: на неё и опирается защита от stampede.
        // Упавшие записи удаляются до завершения, сюда они почти не попадают;
        // но если попали (гонка) — считаем их протухшими.
        var task = entry.Tcs.Task;
        if (!task.IsCompleted)
            return false;
        if (!task.IsCompletedSuccessfully)
            return true;

        return _time.GetElapsedTime(Volatile.Read(ref entry.CompletedAt)) >= _ttl;
    }

    private Task<TValue> Start(
        TKey key,
        Entry entry,
        Func<TKey, Task<TValue>> factory,
        CancellationToken cancellationToken)
    {
        _ = RunFactoryAsync(key, entry, factory); // никогда не бросает: все ошибки уходят в Tcs
        return entry.Tcs.Task.WaitAsync(cancellationToken);
    }

    private async Task RunFactoryAsync(TKey key, Entry entry, Func<TKey, Task<TValue>> factory)
    {
        try
        {
            // factory(key) внутри try: фабрика может бросить синхронно, до возврата Task.
            // Токен вызывающего фабрике НЕ передаём — она общая для всех ожидающих.
            var value = await factory(key).ConfigureAwait(false);

            // TTL — от момента получения значения, а не от старта фабрики
            Volatile.Write(ref entry.CompletedAt, _time.GetTimestamp());
            entry.Tcs.TrySetResult(value);
        }
        catch (OperationCanceledException ex)
        {
            Forget(key, entry);
            entry.Tcs.TrySetCanceled(ex.CancellationToken);
        }
        catch (Exception ex)
        {
            Forget(key, entry);
            entry.Tcs.TrySetException(ex);
        }
    }

    // Удаляем только СВОЮ запись: за это время её мог заменить TryRemove + новый вызов
    private void Forget(TKey key, Entry entry) =>
        _entries.TryRemove(new KeyValuePair<TKey, Entry>(key, entry));
}
