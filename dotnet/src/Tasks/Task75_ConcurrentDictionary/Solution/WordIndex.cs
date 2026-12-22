using System.Collections.Concurrent;

namespace Tasks.Task75_ConcurrentDictionary.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 75. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Каждая отдельная операция ConcurrentDictionary атомарна. А вот цепочка
// из двух операций («прочитал, потом записал») — нет: между ними вклинится
// другой поток.
//
// WordCounter: AddOrUpdate(key, add, update) — готовая атомарная связка
// «если нет — добавь 1, если есть — увеличь». Делегат update может быть
// вызван повторно, если другой поток успел изменить значение (внутри CAS-
// цикл), поэтому он должен быть чистой функцией: `(_, old) => old + 1`.
// Регистр убираем через ToLowerInvariant (или компаратор словаря
// StringComparer.OrdinalIgnoreCase, но тогда в ключе останется регистр первого
// вхождения: для словаря-итога нормализация проще).
//
// OncePerKey: у GetOrAdd(key, factory) есть известная особенность. Если два
// потока одновременно не нашли ключ, ОБА вызовут factory, а в словарь попадёт
// результат одного из них. Это допустимо для дешёвых чистых функций, но
// не для «открыть соединение» или «создать ресурс».
// Приём: хранить в словаре Lazy<TValue> (по умолчанию ExecutionAndPublication).
// Несколько потоков могут создать несколько Lazy, но в словарь попадёт один,
// и только его Value действительно вычисляет значение: дешёвое создание
// пустых Lazy мы не боимся.
//
// Ошибка в factory: Lazy кэширует исключение, и «отравленный» ключ навсегда
// бросал бы одно и то же. Поэтому при ошибке удаляем именно эту запись
// (TryRemove(KeyValuePair) удаляет, только если значение — тот же Lazy)
// и пробрасываем исключение. Следующий вызов начнёт с чистого листа.
// ============================================================================

public sealed class WordCounter
{
    private readonly ConcurrentDictionary<string, int> _counts = new();

    public void Add(string word)
    {
        ArgumentNullException.ThrowIfNull(word);
        _counts.AddOrUpdate(word.ToLowerInvariant(), 1, static (_, old) => old + 1);
    }

    public int Get(string word)
    {
        ArgumentNullException.ThrowIfNull(word);
        return _counts.TryGetValue(word.ToLowerInvariant(), out var count) ? count : 0;
    }

    public IReadOnlyDictionary<string, int> Snapshot() => new Dictionary<string, int>(_counts);
}

public sealed class OncePerKey<TKey, TValue> where TKey : notnull
{
    private readonly ConcurrentDictionary<TKey, Lazy<TValue>> _items = new();

    public TValue GetOrAdd(TKey key, Func<TKey, TValue> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        var lazy = _items.GetOrAdd(key, k => new Lazy<TValue>(() => factory(k)));
        try
        {
            return lazy.Value;
        }
        catch
        {
            _items.TryRemove(new KeyValuePair<TKey, Lazy<TValue>>(key, lazy));
            throw;
        }
    }
}
