namespace Tasks.Task74_AmbientContext.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 74. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// ThreadLocal<T> хранит значение на уровне ПОТОКА ОС. В async-методе после
// каждого await продолжение может выполняться в другом потоке пула, и
// ThreadLocal покажет чужое (или пустое) значение. Годится для кэшей на поток
// (Random, StringBuilder, буферы) и синхронного кода.
//
// AsyncLocal<T> хранит значение в ExecutionContext. Он течёт «вниз»: через
// await и в дочерние Task.Run/Task.Factory (копией). Ребёнок может
// поменять своё значение, родитель этого НЕ увидит (изменения идут только
// вниз по цепочке вызовов). Так работают ambient-данные: CorrelationId,
// текущий пользователь, Activity.Current.
//
// Почему Begin не async: когда async-метод меняет AsyncLocal, изменение живёт
// в копии контекста, которая принадлежит этому методу, и при возврате
// вызывающему ВОССТАНАВЛИВАЕТСЯ. Вызывающий не увидит установленного значения.
// Поэтому устанавливаем значение в обычном синхронном методе.
//
// Dispose возвращает предыдущее значение, а не null: так вложенные области
// работают как стек. Минус паттерна: Dispose в другом контексте выполнения
// (например, в другом await-продолжении) тоже меняет значение только там.
//
// PerThreadCounter: ThreadLocal<int>(trackAllValues: true) хранит ссылки на
// значения всех потоков, поэтому Values даёт доступ ко всем; такой режим
// стоит дороже и нужен только для сводной статистики.
// ============================================================================

public static class RequestContext
{
    private static readonly AsyncLocal<string?> Current = new();

    public static string? CurrentUser => Current.Value;

    public static IDisposable Begin(string user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var previous = Current.Value;
        Current.Value = user;
        return new Restore(previous);
    }

    private sealed class Restore(string? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            Current.Value = previous;
        }
    }
}

public sealed class PerThreadCounter : IDisposable
{
    private readonly ThreadLocal<int> _counter = new(trackAllValues: true);

    public int Increment() => ++_counter.Value;

    public int AllValues => _counter.Values.Sum();

    public void Dispose() => _counter.Dispose();
}
