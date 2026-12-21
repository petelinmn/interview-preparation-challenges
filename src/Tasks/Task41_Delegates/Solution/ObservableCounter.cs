namespace Tasks.Task41_Delegates.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 41. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// event — это делегат, закрытый для внешнего кода: снаружи можно только
// "+=" и "-=", а вызвать его или присвоить "= null" может лишь сам класс.
// Публичное поле-делегат позволило бы любому вызвать событие или стереть
// чужих подписчиков.
//
// Если подписчиков нет, делегат равен null. "Changed?.Invoke(...)" проверяет и
// вызывает атомарно: прочитает поле один раз, и отписка в другом потоке между
// проверкой и вызовом не даст NullReferenceException.
//
// Замыкание: лямбда захватывает САМУ переменную (а не копию значения), и та
// живёт, пока жива лямбда. В MakeCounter у каждого вызова своя "next".
//
// Func<..., TResult> возвращает значение, Action<...> — нет, Predicate<T> —
// это Func<T, bool>.
// ============================================================================

public sealed class ObservableCounter
{
    public event EventHandler<int>? Changed;

    public int Value { get; private set; }

    public void Add(int delta)
    {
        if (delta == 0) return;

        Value += delta;
        Changed?.Invoke(this, Value);
    }

    public void Increment() => Add(1);

    public void Reset() => Add(-Value);
}

public static class Functional
{
    public static Func<T, T> Compose<T>(params Func<T, T>[] steps)
    {
        ArgumentNullException.ThrowIfNull(steps);

        return value =>
        {
            foreach (var step in steps)
                value = step(value);
            return value;
        };
    }

    public static Func<int> MakeCounter(int start = 0)
    {
        var next = start;
        return () => next++;
    }
}
