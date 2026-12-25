namespace Tasks.Task146_OrderedLru;

// ============================================================================
// Задача 146: LRU-кэш на OrderedDictionary<TKey, TValue>
// ============================================================================
//
// Контекст. В .NET 9 появился обобщённый OrderedDictionary<TKey, TValue>
// (System.Collections.Generic): словарь, помнящий порядок вставки, с доступом
// по индексу (GetAt, SetAt, IndexOf, Insert, RemoveAt). Запиши на нём LRU-кэш
// без LinkedList.
//
// Требования:
//   1. new OrderedLru<K,V>(capacity); capacity <= 0 -> ArgumentOutOfRangeException.
//   2. Put(key, value) — добавляет или заменяет значение; ключ становится
//      самым свежим. Если после этого элементов больше capacity, вытесняется
//      самый давний.
//   3. TryGet(key, out value) — найденный ключ становится самым свежим.
//   4. Peek(key, out value) — читает, НЕ меняя свежесть.
//   5. KeysOldestFirst — ключи от самого давнего к самому свежему.
//   6. Count.
//
// Подумай, прежде чем писать:
//   • В какой конец OrderedDictionary удобно складывать «свежие» ключи и откуда
//     вытеснять? (Добавление в конец и удаление с индекса 0.)
//   • Что стоит RemoveAt(0) в OrderedDictionary? (Сдвиг: O(n).) Чем это хуже
//     связного списка и когда для небольшого кэша это неважно?
//   • Как «обновить свежесть» ключа? (Remove + Add заново.)
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task146_"
// ============================================================================

public sealed class OrderedLru<TKey, TValue> where TKey : notnull
{
    public OrderedLru(int capacity) => throw new NotImplementedException();

    public int Count => throw new NotImplementedException();

    public IReadOnlyList<TKey> KeysOldestFirst => throw new NotImplementedException();

    public void Put(TKey key, TValue value) => throw new NotImplementedException();

    public bool TryGet(TKey key, out TValue value) => throw new NotImplementedException();

    public bool Peek(TKey key, out TValue value) => throw new NotImplementedException();
}
