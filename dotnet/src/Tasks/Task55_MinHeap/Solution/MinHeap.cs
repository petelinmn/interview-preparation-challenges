namespace Tasks.Task55_MinHeap.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 55. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Куча — "почти полное" двоичное дерево с инвариантом: родитель не больше
// детей. Хранится в массиве: у узла i дети 2i+1 и 2i+2, родитель (i-1)/2.
// Дерево всегда плотно заполнено слева направо, поэтому дыр в массиве нет и
// высота дерева — log2(n).
//
// Push: кладём в конец и "всплываем" (sift up), пока родитель больше.
// Pop: корень — минимум. Последний элемент переносим в корень и "тонем"
// (sift down), каждый раз меняясь с меньшим из детей. Так массив остаётся
// плотным.
//
// Peek — это просто _items[0], O(1). Отсортированный список даёт O(1) на
// минимум, но O(n) на вставку; куча — O(log n) на обе операции, и этого
// хватает для очередей с приоритетом, алгоритма Дейкстры, k-way merge.
//
// В .NET есть готовый PriorityQueue<TElement, TPriority>.
// ============================================================================

public sealed class MinHeap<T>
{
    private readonly List<T> _items = [];
    private readonly IComparer<T> _comparer;

    public MinHeap(IComparer<T>? comparer = null) => _comparer = comparer ?? Comparer<T>.Default;

    public int Count => _items.Count;

    public void Push(T item)
    {
        _items.Add(item);
        SiftUp(_items.Count - 1);
    }

    public T Peek()
    {
        if (_items.Count == 0) throw new InvalidOperationException("Heap is empty.");
        return _items[0];
    }

    public T Pop()
    {
        var top = Peek();
        var last = _items[^1];
        _items.RemoveAt(_items.Count - 1);

        if (_items.Count > 0)
        {
            _items[0] = last;
            SiftDown(0);
        }

        return top;
    }

    private void SiftUp(int index)
    {
        while (index > 0)
        {
            var parent = (index - 1) / 2;
            if (_comparer.Compare(_items[index], _items[parent]) >= 0) break;

            Swap(index, parent);
            index = parent;
        }
    }

    private void SiftDown(int index)
    {
        var count = _items.Count;
        while (true)
        {
            var left = 2 * index + 1;
            if (left >= count) break;

            var right = left + 1;
            var smaller = right < count && _comparer.Compare(_items[right], _items[left]) < 0 ? right : left;
            if (_comparer.Compare(_items[smaller], _items[index]) >= 0) break;

            Swap(index, smaller);
            index = smaller;
        }
    }

    private void Swap(int a, int b) => (_items[a], _items[b]) = (_items[b], _items[a]);
}
