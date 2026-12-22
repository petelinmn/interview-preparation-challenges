namespace Tasks.Task55_MinHeap;

// ============================================================================
// Задача 55: двоичная куча (приоритетная очередь)
// ============================================================================
//
// Реализуй MinHeap<T> на массиве/списке, без PriorityQueue<,> и SortedSet.
//
// Требования:
//   1. Push(item) — добавить элемент: O(log n).
//   2. Pop() — убрать и вернуть наименьший элемент: O(log n).
//   3. Peek() — наименьший элемент без удаления: O(1).
//   4. Count — число элементов.
//   5. Пустая куча: Pop и Peek бросают InvalidOperationException.
//   6. Порядок задаёт IComparer<T> из конструктора; по умолчанию —
//      Comparer<T>.Default. С обратным компаратором получается куча максимума.
//   7. Дубликаты разрешены. Pop() выдаёт элементы по неубыванию.
//
// Подумай, прежде чем писать:
//   • Как хранить дерево в массиве: где дети узла i, где его родитель?
//   • Что такое "просеивание вверх" и "вниз" (sift up/down)?
//   • Почему Pop берёт последний элемент и ставит в корень?
//   • Чем куча отличается от отсортированного списка по скорости операций?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task55_"
// ============================================================================

public sealed class MinHeap<T>
{
    public MinHeap(IComparer<T>? comparer = null) => throw new NotImplementedException();

    public int Count => throw new NotImplementedException();

    public void Push(T item) => throw new NotImplementedException();

    public T Peek() => throw new NotImplementedException();

    public T Pop() => throw new NotImplementedException();
}
