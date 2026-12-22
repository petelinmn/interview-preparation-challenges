namespace Tasks.Task11_MinStack.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 11. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Идея: минимум стека зависит только от элементов, лежащих НИЖЕ, и не
// меняется, пока они на месте. Поэтому вместе с каждым элементом храним
// "минимум среди него и всех, кто под ним". Тогда:
//   Push    — min = Min(item, min вершины) — O(1);
//   Pop     — просто снимаем пару, минимум "откатывается" сам — O(1);
//   GetMin  — min у вершины — O(1).
//
// Почему одного поля _min мало: Push(3), Push(1), Pop() — минимум снова 3,
// но узнать это без перебора не из чего.
//
// Экономный вариант по памяти: второй стек, куда кладём элемент, только
// если он <= текущего минимума (именно <=, иначе сломаются дубликаты:
// Push(1), Push(1), Pop() — минимум должен остаться 1). При Pop снимаем
// со второго стека, если снятый элемент равен его вершине.
// Если минимум меняется редко, второй стек намного короче основного.
//
// Ещё вопрос с собеседования: "а очередь с минимумом?" — две MinStack
// (входная и выходная), как в очереди на двух стеках. Амортизированно O(1).
// ============================================================================

public sealed class MinStack<T>
{
    private readonly record struct Item(T Value, T Min);

    private readonly Stack<Item> _items = new();
    private readonly IComparer<T> _comparer;

    public MinStack(IComparer<T>? comparer = null)
    {
        _comparer = comparer ?? Comparer<T>.Default;
    }

    public int Count => _items.Count;

    public void Push(T item)
    {
        var min = _items.TryPeek(out var top) && _comparer.Compare(top.Min, item) < 0
            ? top.Min
            : item;

        _items.Push(new Item(item, min));
    }

    public T Pop()
    {
        EnsureNotEmpty();
        return _items.Pop().Value;
    }

    public T Peek()
    {
        EnsureNotEmpty();
        return _items.Peek().Value;
    }

    public T GetMin()
    {
        EnsureNotEmpty();
        return _items.Peek().Min;
    }

    private void EnsureNotEmpty()
    {
        if (_items.Count == 0)
            throw new InvalidOperationException("The stack is empty.");
    }
}
