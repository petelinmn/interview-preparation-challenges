namespace Tasks.Task151_OrderedMap;

// ============================================================================
// Задача 151: упорядоченный словарь настроек (OrderedDictionary)
// ============================================================================
//
// Контекст. Конфигурационный файл (как JSON-объект или .env) нужно читать,
// править и писать обратно, СОХРАНЯЯ порядок ключей. Dictionary порядка не
// гарантирует, SortedDictionary сортирует по ключу — не то. Подходит
// OrderedDictionary<TKey, TValue> (.NET 9): порядок вставки + индексы.
//
// Сделай OrderedMap поверх него (ключи — строки, сравнение порядковое,
// с учётом регистра):
//   1. Set(key, value) — если ключ есть, меняет значение на ТОМ ЖЕ месте;
//      иначе добавляет в конец.
//   2. Get(key) — значение; нет ключа -> KeyNotFoundException.
//   3. Keys — ключи в текущем порядке.
//   4. MoveToFront(key) — переносит запись в начало; нет ключа ->
//      KeyNotFoundException.
//   5. InsertAfter(after, key, value) — вставляет новую запись сразу после
//      ключа after. Нет after -> KeyNotFoundException; key уже есть ->
//      ArgumentException.
//   6. Rename(oldKey, newKey) — меняет ключ, запись остаётся на месте и со
//      значением. Нет oldKey -> KeyNotFoundException; newKey уже есть ->
//      ArgumentException; oldKey == newKey -> ничего не делает.
//   7. Remove(key) — true, если удалено.
//
// Подумай, прежде чем писать:
//   • Что делает индексатор dict[key] = v у OrderedDictionary для
//     существующего ключа: меняет значение на месте или переносит в конец?
//   • Какие методы дают позицию: IndexOf(key), GetAt(i), SetAt(i, v),
//     Insert(i, key, v), RemoveAt(i)?
//   • Rename через «Remove + Add» ломает порядок. Как сделать правильно?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task151_"
// ============================================================================

public sealed class OrderedMap
{
    public IReadOnlyList<string> Keys => throw new NotImplementedException();

    public void Set(string key, string value) => throw new NotImplementedException();

    public string Get(string key) => throw new NotImplementedException();

    public void MoveToFront(string key) => throw new NotImplementedException();

    public void InsertAfter(string after, string key, string value) => throw new NotImplementedException();

    public void Rename(string oldKey, string newKey) => throw new NotImplementedException();

    public bool Remove(string key) => throw new NotImplementedException();
}
