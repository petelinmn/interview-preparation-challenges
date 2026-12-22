namespace Tasks.Task75_ConcurrentDictionary;

// ============================================================================
// Задача 75: ConcurrentDictionary и его подводные камни
// ============================================================================
//
// Ознакомительная задача: ConcurrentDictionary потокобезопасен на уровне
// ОТДЕЛЬНЫХ операций, но не на уровне ваших «проверил, потом сделал».
//
// 1. WordCounter
//    • Add(word) — увеличить счётчик слова на 1 (регистр НЕ важен:
//      "Cat" и "cat" — одно слово). Потокобезопасно: 8 потоков по 1000 Add
//      одного слова дают ровно 8000.
//    • Get(word) — текущее значение (0, если слова не было).
//    • Snapshot() — копия {слово(в нижнем регистре): счётчик}.
//    Нельзя: `dict[key] = dict[key] + 1` и TryGetValue + индексатор.
//
// 2. OncePerKey<TKey, TValue>
//    GetOrAdd(key, factory) — вернуть значение для ключа, вызвав factory
//    РОВНО ОДИН РАЗ на ключ, даже при гонке потоков. Разные ключи
//    вычисляются независимо и параллельно.
//    Готовый ConcurrentDictionary.GetOrAdd(key, factory) для этого НЕ годится:
//    он может вызвать factory несколько раз, а сохранит только один результат.
//
// Подумай, прежде чем писать:
//   • Какие методы ConcurrentDictionary атомарны, а какие — нет?
//   • Как гарантируют уникальный вызов factory: Lazy<T> внутри значений?
//   • Что произойдёт, если factory бросит исключение? (Решение пусть
//     сохраняет простое поведение: исключение для этого вызова, а запись
//     в словаре не должна «отравлять» ключ навсегда.)
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task75_"
// ============================================================================

public sealed class WordCounter
{
    public void Add(string word) => throw new NotImplementedException();

    public int Get(string word) => throw new NotImplementedException();

    public IReadOnlyDictionary<string, int> Snapshot() => throw new NotImplementedException();
}

public sealed class OncePerKey<TKey, TValue> where TKey : notnull
{
    public TValue GetOrAdd(TKey key, Func<TKey, TValue> factory) => throw new NotImplementedException();
}
