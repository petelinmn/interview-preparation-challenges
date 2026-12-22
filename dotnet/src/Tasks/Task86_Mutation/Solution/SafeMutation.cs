namespace Tasks.Task86_Mutation.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 86. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// List<T> хранит внутри счётчик версий. Любое изменение (Add, Remove, Sort...)
// увеличивает его, а enumerator запоминает версию при создании и проверяет
// её на каждом MoveNext. Не совпало — InvalidOperationException. Поэтому
// foreach (var x in list) list.Remove(x) падает.
//
// Способы безопасно удалять:
//   • индексный цикл с конца (`for (i = Count-1; i >= 0; i--) RemoveAt(i)`):
//     безопасно, но O(n²) из-за сдвигов;
//   • «уплотнение» за O(n), как в решении: идём двумя указателями — read
//     пробегает всех, write указывает, куда класть оставшихся. В конце одним
//     вызовом RemoveRange(write, ...) отрезаем хвост. Так устроен и сам
//     RemoveAll;
//   • собрать список «на удаление» отдельно и удалить после цикла;
//   • создать новый список через LINQ.
//
// Dictionary<K,V>. Начиная с .NET Core 3.0 Remove и Clear во время
// перечисления РАЗРЕШЕНЫ и не инвалидируют enumerator (в .NET Framework
// это было нельзя). А вот добавление и замена значения по ключу — нет
// (увеличивается версия). Мы всё равно собираем ключи заранее: этот вариант
// работает во ВСЕХ версиях и не зависит от тонкостей реализации.
//
// EventBus. Классическая ловушка событий: обработчик отписывается или
// подписывается из самого обработчика, пока идёт рассылка. Решение —
// «копирование при записи» (copy-on-write): список обработчиков хранится как
// неизменяемый массив; Subscribe/Unsubscribe под lock создают НОВЫЙ массив, а
// Publish один раз читает ссылку на текущий массив и перебирает его.
// Блокировка на время вызова обработчиков не нужна, и обработчик может
// спокойно обращаться к шине (иначе возможен deadlock). Это та же идея,
// по которой устроены события C# (делегаты неизменяемы, += создаёт новый).
//
// Ошибки обработчиков: если первый обработчик упал, остальные всё равно
// должны получить сообщение. Копим исключения и бросаем AggregateException.
// ============================================================================

public static class SafeMutation
{
    public static int RemoveWhere<T>(List<T> list, Predicate<T> match)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(match);

        var write = 0;
        for (var read = 0; read < list.Count; read++)
        {
            var item = list[read];
            if (match(item)) continue;

            if (write != read) list[write] = item;
            write++;
        }

        var removed = list.Count - write;
        list.RemoveRange(write, removed);
        return removed;
    }

    public static int RemoveEntries<TKey, TValue>(Dictionary<TKey, TValue> dictionary, Func<TKey, TValue, bool> match)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(match);

        var doomed = dictionary.Where(pair => match(pair.Key, pair.Value)).Select(pair => pair.Key).ToList();
        foreach (var key in doomed)
            dictionary.Remove(key);

        return doomed.Count;
    }
}

public sealed class EventBus<T>
{
    private readonly object _gate = new();
    private Subscription[] _subscriptions = [];

    public IDisposable Subscribe(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        var subscription = new Subscription(this, handler);
        lock (_gate)
            _subscriptions = [.. _subscriptions, subscription];

        return subscription;
    }

    public void Publish(T message)
    {
        var snapshot = Volatile.Read(ref _subscriptions);
        List<Exception>? errors = null;

        foreach (var subscription in snapshot)
        {
            try
            {
                subscription.Handler(message);
            }
            catch (Exception ex)
            {
                (errors ??= []).Add(ex);
            }
        }

        if (errors is not null)
            throw new AggregateException(errors);
    }

    private void Unsubscribe(Subscription subscription)
    {
        lock (_gate)
            _subscriptions = _subscriptions.Where(s => !ReferenceEquals(s, subscription)).ToArray();
    }

    private sealed class Subscription(EventBus<T> owner, Action<T> handler) : IDisposable
    {
        private int _disposed;

        public Action<T> Handler { get; } = handler;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.Unsubscribe(this);
        }
    }
}
