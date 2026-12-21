namespace Tasks.Task70_ReadWriteLock;

// ============================================================================
// Задача 70: Хранилище «много читают, редко пишут» (ReaderWriterLockSlim)
// ============================================================================
//
// Ознакомительная задача: блокировка «читатели / писатель». Много потоков
// могут читать одновременно, а писатель — только в одиночку.
//
// Требования (Dictionary внутри; TKey : notnull):
//   1. TryGet(key, out value) — чтение под read-блокировкой.
//   2. Set(key, value) — запись под write-блокировкой (добавить или заменить).
//   3. Remove(key) — true, если ключ был.
//   4. Count — число элементов.
//   5. GetOrAdd(key, factory) — вернуть существующее значение; если его нет,
//      вызвать factory РОВНО ОДИН РАЗ, сохранить и вернуть. Даже при сотне
//      потоков, пришедших за одним ключом одновременно. Пока factory
//      работает, остальные читатели не должны блокироваться, а писатели и
//      другие GetOrAdd — ждут. Если factory бросила исключение, блокировки
//      освобождаются и хранилище остаётся рабочим.
//   6. Snapshot() — независимая копия (Dictionary), которую можно
//      безопасно менять и перебирать.
//   7. Класс IDisposable: освобождает блокировку.
//
// Подумай, прежде чем писать:
//   • Почему нельзя просто «прочитать под read-lock, а при отсутствии
//     взять write-lock» и вызвать factory?
//   • Что такое upgradeable read lock и сколько потоков может его держать?
//   • Почему блокировки освобождаются в finally?
//   • В каких случаях обычный lock проще и быстрее, чем ReaderWriterLockSlim?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task70_"
// ============================================================================

public sealed class ReadMostlyStore<TKey, TValue> : IDisposable where TKey : notnull
{
    public int Count => throw new NotImplementedException();

    public bool TryGet(TKey key, out TValue? value) => throw new NotImplementedException();

    public void Set(TKey key, TValue value) => throw new NotImplementedException();

    public bool Remove(TKey key) => throw new NotImplementedException();

    public TValue GetOrAdd(TKey key, Func<TKey, TValue> factory) => throw new NotImplementedException();

    public Dictionary<TKey, TValue> Snapshot() => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
