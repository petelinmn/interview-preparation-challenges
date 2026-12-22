namespace Tasks.Task86_Mutation;

// ============================================================================
// Задача 86: Изменение коллекции во время обхода
// ============================================================================
//
// Ознакомительная задача: «Collection was modified; enumeration operation
// may not execute» — одно из самых частых исключений.
//
// 1. SafeMutation.RemoveWhere(list, match) -> int
//    Удаляет из списка все элементы, для которых match == true, возвращает
//    сколько удалено. Порядок оставшихся сохраняется. За O(n): нельзя
//    удалять по одному через RemoveAt (O(n²)) и нельзя использовать
//    List.RemoveAll (смысл задачи — понять, как это устроено).
//
// 2. SafeMutation.RemoveEntries(dictionary, match) -> int
//    Удаляет записи словаря, для которых match(key, value) == true,
//    возвращает число удалённых.
//
// 3. EventBus<T>:
//    • Subscribe(handler) -> IDisposable: Dispose отписывает (повторный
//      Dispose безопасен);
//    • Publish(message) вызывает обработчики в порядке подписки. Набор
//      обработчиков фиксируется В НАЧАЛЕ Publish: те, кто отписался или
//      подписался во время рассылки (в том числе из обработчика), не
//      влияют на ТЕКУЩУЮ рассылку, но учитываются в следующих;
//    • исключения обработчиков не мешают остальным: после рассылки
//      бросается AggregateException со всеми.
//    • потокобезопасно.
//
// Подумай, прежде чем писать:
//   • Почему foreach падает, если изменить список внутри цикла? Как это
//     обнаруживает List<T>?
//   • Можно ли удалять из Dictionary<K,V> во время foreach (с .NET Core 3.0)?
//     А добавлять?
//   • Копия «на момент вызова» (snapshot): как сделать её дёшево и без
//     блокировки на время вызова чужих обработчиков?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task86_"
// ============================================================================

public static class SafeMutation
{
    public static int RemoveWhere<T>(List<T> list, Predicate<T> match) => throw new NotImplementedException();

    public static int RemoveEntries<TKey, TValue>(Dictionary<TKey, TValue> dictionary, Func<TKey, TValue, bool> match)
        where TKey : notnull => throw new NotImplementedException();
}

public sealed class EventBus<T>
{
    public IDisposable Subscribe(Action<T> handler) => throw new NotImplementedException();

    public void Publish(T message) => throw new NotImplementedException();
}
