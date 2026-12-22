using Tasks.Task1b_SimpleLru;

namespace Tasks.Tests;

// ============================================================================
// Тесты потокобезопасности для SimpleLruCache.
//
// Без синхронизации они должны падать: исключениями из LinkedList,
// превышением capacity или рассинхронизацией словаря и списка.
// Гонки недетерминированы, поэтому тесты создают максимальную конкуренцию:
//   • все потоки стартуют одновременно (Barrier);
//   • потоков больше, чем ядер;
//   • много операций над маленьким набором "горячих" ключей.
//
// Timeout — на случай, если повреждённый список зациклится и операция
// повиснет навсегда (это тоже реальный симптом гонки).
//
// Запуск:  dotnet test --filter "FullyQualifiedName~Task1b_SimpleLruCacheConcurrency"
// ============================================================================
public class Task1b_SimpleLruCacheConcurrencyTests
{
    private const int TimeoutMs = 15_000;
    private static readonly int ThreadCount = Math.Max(4, Environment.ProcessorCount * 2);

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentGets_OnHotKeys_DoNotCorruptList()
    {
        // TryGet — это запись: он переносит узел в конец списка.
        // Два потока, двигающие один и тот же узел, ломают LinkedList.
        const int capacity = 8;
        var cache = new SimpleLruCache<int, int>(capacity);
        for (var k = 0; k < capacity; k++)
            cache.Put(k, k * 10);

        await RunConcurrently(ThreadCount, (worker, rnd) =>
        {
            for (var i = 0; i < 200_000; i++)
            {
                var key = rnd.Next(0, capacity);
                Assert.True(cache.TryGet(key, out var value), $"Key {key} disappeared, but only reads were performed");
                Assert.Equal(key * 10, value);
            }
        });

        Assert.Equal(capacity, cache.Count);
        AssertCacheIsConsistent(cache, capacity);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentPuts_OfNewKeys_RespectCapacity()
    {
        // Check-then-act в Put: несколько потоков одновременно видят
        // "места нет" и вытесняют один и тот же First, или наоборот
        // одновременно решают, что место есть.
        const int capacity = 16;
        var cache = new SimpleLruCache<int, int>(capacity);

        await RunConcurrently(ThreadCount, (worker, rnd) =>
        {
            for (var i = 0; i < 100_000; i++)
            {
                var key = worker * 1_000_000 + i; // уникальные ключи у каждого потока
                cache.Put(key, key * 10);

                var count = cache.Count;
                Assert.True(count <= capacity, $"Count = {count} exceeded capacity = {capacity}");
            }
        });

        // Ключей было положено намного больше capacity — кэш должен быть полон, не больше и не меньше.
        Assert.Equal(capacity, cache.Count);
        AssertCacheIsConsistent(cache, capacity);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentUpdates_OfSameKeys_DoNotCreateDuplicates()
    {
        // Put существующего ключа: два потока одновременно видят "ключа нет"
        // и оба добавляют узел — в списке появляется дубликат, словарь
        // ссылается только на один из них.
        const int capacity = 4;
        var cache = new SimpleLruCache<int, int>(capacity);

        await RunConcurrently(ThreadCount, (worker, rnd) =>
        {
            for (var i = 0; i < 200_000; i++)
            {
                var key = rnd.Next(0, capacity); // ключей ровно столько, сколько capacity
                cache.Put(key, key * 10);
            }
        });

        // Уникальных ключей ровно capacity — ни один не должен быть вытеснен.
        Assert.Equal(capacity, cache.Count);
        for (var k = 0; k < capacity; k++)
        {
            Assert.True(cache.TryGet(k, out var value), $"Key {k} was evicted, but there were never more than {capacity} distinct keys");
            Assert.Equal(k * 10, value);
        }

        AssertCacheIsConsistent(cache, capacity);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MixedOperations_PreserveInvariants()
    {
        // Реалистичная нагрузка: чтения, обновления и вытеснения вперемешку.
        const int capacity = 32;
        var cache = new SimpleLruCache<int, int>(capacity);

        await RunConcurrently(ThreadCount, (worker, rnd) =>
        {
            for (var i = 0; i < 200_000; i++)
            {
                var key = rnd.Next(0, capacity * 2);
                if (rnd.Next(3) == 0)
                {
                    cache.Put(key, key * 10);
                }
                else if (cache.TryGet(key, out var value))
                {
                    // Значение для ключа всегда одно и то же — любое другое означает,
                    // что узел/словарь перепутаны.
                    Assert.Equal(key * 10, value);
                }
            }
        });

        Assert.True(cache.Count <= capacity, $"Count = {cache.Count}, capacity = {capacity}");
        AssertCacheIsConsistent(cache, capacity);
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>
    /// Запускает workers на отдельных потоках и отпускает их одновременно.
    /// LongRunning — чтобы не зависеть от разгона пула потоков: иначе Barrier
    /// мог бы ждать участников, которые ещё не получили поток.
    /// </summary>
    private static async Task RunConcurrently(int workers, Action<int, Random> body)
    {
        // await внутри using — barrier живёт, пока не завершатся все потоки.
        using var barrier = new Barrier(workers);
        var tasks = Enumerable.Range(0, workers)
            .Select(w => Task.Factory.StartNew(() =>
            {
                var rnd = new Random(w);
                barrier.SignalAndWait();
                body(w, rnd);
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))
            .ToArray();

        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Проверка после конкурентной фазы, уже в одном потоке.
    /// Полностью "перезаливаем" кэш новыми ключами. Если словарь и список
    /// рассинхронизировались (дубликаты узлов, утёкшие записи словаря,
    /// порванные ссылки), это проявится здесь: исключением, неверным Count
    /// или потерянными/лишними ключами.
    /// </summary>
    private static void AssertCacheIsConsistent(SimpleLruCache<int, int> cache, int capacity)
    {
        const int freshBase = -1_000_000; // таких ключей в конкурентной фазе не было

        for (var i = 0; i < capacity; i++)
            cache.Put(freshBase - i, i);

        Assert.Equal(capacity, cache.Count);

        for (var i = 0; i < capacity; i++)
        {
            Assert.True(cache.TryGet(freshBase - i, out var value), $"Fresh key #{i} is missing: cache state is corrupted");
            Assert.Equal(i, value);
        }

        // Ещё один полный круг: каждый старый узел должен корректно вытесниться.
        for (var i = 0; i < capacity; i++)
            cache.Put(freshBase - capacity - i, i);

        Assert.Equal(capacity, cache.Count);
        for (var i = 0; i < capacity; i++)
            Assert.False(cache.TryGet(freshBase - i, out _), $"Key #{i} should have been evicted: cache state is corrupted");
    }
}
