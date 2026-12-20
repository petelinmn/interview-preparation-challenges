using System.Collections;

namespace Tasks.Task12_RingBuffer.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 12. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Поля: массив фиксированного размера, _start — позиция самого старого
// элемента, _count — сколько элементов занято. Логический элемент i лежит
// в позиции (_start + i) % Capacity — массив "закольцован".
//
//   Add, буфер не полон: пишем в (_start + _count) % Capacity, _count++.
//   Add, буфер полон:    эта позиция == _start, т.е. затираем самый старый
//                        и сдвигаем _start на 1 — теперь старейший следующий.
//
// Всё O(1): ни сдвигов, ни выделения памяти после конструктора.
//
// Clear обнуляет массив (Array.Clear): иначе буфер продолжает держать
// ссылки на старые объекты, и GC не может их собрать — утечка памяти,
// хотя Count == 0.
//
// Альтернатива — один монотонный счётчик long _written ("сколько добавлено
// за всё время"): Count = Min(_written, Capacity), первый элемент —
// _written - Capacity. Состояния меньше (одно поле вместо двух), а счётчик
// заодно даёт порядковый номер каждого элемента: "сколько всего было",
// "что нового с прошлого чтения", "сколько я пропустил" (так устроены
// LMAX Disruptor и подобные буферы). Обязательно long: int переполнится
// после ~2,1 млрд Add, и буфер сломается навсегда.
//
// Что можно добавить (вопросы "на подумать"):
//   • защита от изменения во время foreach — поле _version, которое Add/Clear
//     увеличивают, а перечислитель сверяет (так делает List<T>);
//   • вместо % — "if (++i == Capacity) i = 0": деление дороже сравнения;
//   • если Capacity — степень двойки, то i & (Capacity - 1).
// ============================================================================

public sealed class RingBuffer<T> : IEnumerable<T>
{
    private readonly T[] _items;
    private int _start;
    private int _count;

    public RingBuffer(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _items = new T[capacity];
    }

    public int Capacity => _items.Length;

    public int Count => _count;

    public T this[int index]
    {
        get
        {
            // (uint) — одна проверка вместо двух: отрицательный index станет огромным
            if ((uint)index >= (uint)_count)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Index must be in [0, {_count}).");

            return _items[(_start + index) % Capacity];
        }
    }

    public void Add(T item)
    {
        _items[(_start + _count) % Capacity] = item;

        if (_count < Capacity)
            _count++;
        else
            _start = (_start + 1) % Capacity; // затёрли самый старый — старейшим стал следующий
    }

    public void Clear()
    {
        Array.Clear(_items); // отпускаем ссылки для GC
        _start = 0;
        _count = 0;
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (var i = 0; i < _count; i++)
            yield return _items[(_start + i) % Capacity];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
