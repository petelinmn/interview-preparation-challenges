namespace Tasks.Task60_KWayMerge.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 60. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Идея: держим в min-куче по одному "текущему" элементу каждого источника.
// Минимум в куче — следующий элемент результата. Выдав его, берём следующий
// элемент ТОГО ЖЕ источника и кладём в кучу. Куча содержит не больше K
// элементов, поэтому шаг стоит O(log K).
//
// Приоритет — пара (значение, номер источника): при равных значениях выигрывает
// меньший номер, это и даёт стабильность.
//
// Энумераторы нужно закрыть при любом исходе. Метод с yield компилируется в
// конечный автомат; если потребитель прекращает перебор (Take, break),
// вызывается Dispose итератора, и блок finally выполняется. Поэтому "try/finally"
// вокруг всего цикла — правильное место для закрытия.
//
// Проверка аргументов вынесена из итератора, чтобы ArgumentNullException
// срабатывал при вызове Merge, а не при первом MoveNext.
// ============================================================================

public static class KWayMerge
{
    public static IEnumerable<T> Merge<T>(IEnumerable<IEnumerable<T>> sources, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(sources);
        return MergeIterator(sources, comparer ?? Comparer<T>.Default);
    }

    private static IEnumerable<T> MergeIterator<T>(IEnumerable<IEnumerable<T>> sources, IComparer<T> comparer)
    {
        var enumerators = new List<IEnumerator<T>>();
        try
        {
            var heap = new PriorityQueue<int, (T Value, int Source)>(Comparer<(T Value, int Source)>.Create((a, b) =>
            {
                var byValue = comparer.Compare(a.Value, b.Value);
                return byValue != 0 ? byValue : a.Source.CompareTo(b.Source);
            }));

            foreach (var source in sources)
            {
                var enumerator = source.GetEnumerator();
                enumerators.Add(enumerator);

                var index = enumerators.Count - 1;
                if (enumerator.MoveNext())
                    heap.Enqueue(index, (enumerator.Current, index));
            }

            while (heap.TryDequeue(out var sourceIndex, out var head))
            {
                yield return head.Value;

                var next = enumerators[sourceIndex];
                if (next.MoveNext())
                    heap.Enqueue(sourceIndex, (next.Current, sourceIndex));
            }
        }
        finally
        {
            foreach (var enumerator in enumerators)
                enumerator.Dispose();
        }
    }
}
