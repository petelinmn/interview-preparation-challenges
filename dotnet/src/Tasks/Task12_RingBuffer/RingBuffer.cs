using System.Collections;

namespace Tasks.Task12_RingBuffer;

// ============================================================================
// Задача 12: кольцевой буфер (последние N элементов)
// ============================================================================
//
// Контекст. Страница диагностики сервиса показывает последние 100 ошибок.
// Хранить все ошибки нельзя (память), а удалять первый элемент из List
// на каждую новую ошибку — O(n). Нужен буфер фиксированного размера,
// где новый элемент вытесняет самый старый.
//
// Требования:
//   1. Capacity задаётся в конструкторе; capacity <= 0 -> ArgumentOutOfRangeException.
//   2. Add(item): если место есть — добавляет; если буфер полон —
//      ЗАТИРАЕТ самый старый элемент. Add — O(1), никаких сдвигов массива.
//   3. Count — сколько элементов сейчас (не больше Capacity).
//   4. Индексатор this[i]: [0] — самый старый, [Count - 1] — самый новый.
//      i < 0 или i >= Count -> ArgumentOutOfRangeException. Только чтение.
//   5. Перечисление (foreach) — от самого старого к самому новому.
//   6. Clear() — буфер пуст, Capacity прежняя, им можно пользоваться дальше.
//   7. null-значения допустимы (если T — ссылочный тип).
//   8. Буфер живёт столько же, сколько сервис: он должен работать после
//      сколь угодно большого числа Add (больше int.MaxValue — тоже).
//   9. Add внутри foreach — ошибка вызывающего кода, но перечисление не
//      должно из-за неё зависнуть: либо завершиться, либо бросить
//      InvalidOperationException (как List<T>).
//
// Потокобезопасность НЕ нужна. Внутри — обычный массив T[capacity];
// Queue<T>, LinkedList<T> и т.п. не используем.
//
// Подумай, прежде чем писать:
//   • Какие поля нужны, кроме массива? Хватит ли "индекса начала" и Count?
//   • Как по логическому индексу i найти позицию в массиве?
//   • Зачем в Clear() обнулять массив, если Count и так станет 0?
//     (Подсказка: сборщик мусора.)
//   • Что делает List<T>, если коллекцию изменили во время foreach?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task12"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Поля: T[] _items, int _start (где самый старый), int _count.
//   2. Позиция логического элемента i: (_start + i) % Capacity.
//   3. Новый элемент пишется в позицию (_start + _count) % Capacity.
//      Если буфер полон, эта позиция совпадает с _start — сдвинь _start.
// ============================================================================

public sealed class RingBuffer<T> : IEnumerable<T>
{
    private int _capacity;
    private T[] arr;
    // Сколько элементов добавлено за всё время (порядковый номер следующего).
    // long, а не int: int переполнился бы после ~2,1 млрд Add,
    // long хватит на ~290 млн лет при 1000 Add в секунду.
    private long _index;

    public RingBuffer(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException();
        _capacity = capacity;
        arr = new T[_capacity];
    }

    public int Capacity => _capacity;

    public int Count => (int)Math.Min(_index, _capacity);

    public T this[int index]
    {
        get
        {
            if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException();
            
            var firstPosition = GetFirstPosition();
            return arr[(int)((firstPosition + index) % _capacity)];
        }
    }

    public void Add(T item)
    {
        arr[(int)(_index++ % _capacity)] = item;
    }

    public void Clear()
    {
        _index = 0;
        arr = new T[_capacity];
    }

    public IEnumerator<T> GetEnumerator()
    {
        // Границы фиксируем один раз: иначе Add внутри foreach двигает _index
        // вместе с i, и цикл никогда не кончается.
        var firstPosition = GetFirstPosition();
        var end = _index;
        for (var i = firstPosition; i < end; i++)
        {
            yield return arr[(int)(i % _capacity)];
        }
    }

    private long GetFirstPosition() => Math.Max(0, _index - _capacity);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
