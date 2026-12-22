namespace Tasks.Task53_StackQueue.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 53. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Два стека: _in принимает новые элементы, _out отдаёт старые. Если
// переложить _in в _out по одному (pop -> push), порядок меняется на
// противоположный: самый старый элемент оказывается сверху _out.
//
// Перекладывать нужно ТОЛЬКО когда _out пуст. Пока в нём что-то есть, его
// верх — это самый старый элемент очереди (все остальные в _out моложе него,
// но старше всего в _in).
//
// Амортизация: каждый элемент за всё время перекладывается максимум один
// раз (из _in в _out), значит, на n операций уходит O(n) работы, то есть в
// среднем O(1) на операцию, хотя отдельный Dequeue может занять O(n).
// ============================================================================

public sealed class StackQueue<T>
{
    private readonly Stack<T> _in = new();
    private readonly Stack<T> _out = new();

    public int Count => _in.Count + _out.Count;

    public void Enqueue(T item) => _in.Push(item);

    public T Dequeue()
    {
        MoveIfNeeded();
        return _out.Pop();
    }

    public T Peek()
    {
        MoveIfNeeded();
        return _out.Peek();
    }

    private void MoveIfNeeded()
    {
        if (_out.Count > 0) return;
        if (_in.Count == 0) throw new InvalidOperationException("Queue is empty.");

        while (_in.Count > 0)
            _out.Push(_in.Pop());
    }
}
