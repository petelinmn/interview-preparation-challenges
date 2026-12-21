namespace Tasks.Task71_Interlocked.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 71. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// `x++` — это три шага: прочитать, прибавить, записать. Два потока могут
// прочитать одно значение и потерять один из инкрементов. Interlocked
// выполняет «прочитать-изменить-записать» одной неделимой инструкцией
// процессора.
//
// Какое значение возвращают:
//   Increment / Decrement / Add — НОВОЕ значение;
//   Exchange / CompareExchange  — СТАРОЕ значение (то, что лежало до вызова).
//
// OnceFlag: CompareExchange(ref state, 1, 0) записывает 1 только если там
// был 0, и возвращает старое значение. Если вернулся 0, то это МЫ поставили
// флаг, и только один поток в мире получит именно такой результат.
//
// Stock.TryTake — классический CAS-цикл:
//   1. прочитали current;
//   2. решили, каким будет новое значение (current - 1, если current > 0);
//   3. CompareExchange(ref x, new, current): запись пройдёт, только если с
//      момента чтения значение никто не менял; иначе повторяем с шага 1.
// Просто Interlocked.Decrement не годится: он уведёт запас в минус, а
// «откатить» потом нельзя, так как другие потоки уже могли увидеть -1.
//
// IdGenerator.Reserve: Interlocked.Add возвращает НОВОЕ значение (конец
// диапазона), поэтому начало = new - count + 1.
//
// Volatile.Read нужен, чтобы читать актуальное значение, а не копию,
// закэшированную компилятором или процессором. Interlocked уже содержит
// барьер памяти, а обычное чтение поля — нет.
//
// Ограничения: Interlocked работает с одним полем. Как только нужно менять
// ДВА значения согласованно — берите lock.
// ============================================================================

public sealed class OnceFlag
{
    private int _state;

    public bool IsSet => Volatile.Read(ref _state) == 1;

    public bool TrySet() => Interlocked.CompareExchange(ref _state, 1, 0) == 0;
}

public sealed class Stock
{
    private int _available;

    public Stock(int initial)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(initial);
        _available = initial;
    }

    public int Available => Volatile.Read(ref _available);

    public bool TryTake()
    {
        while (true)
        {
            var current = Volatile.Read(ref _available);
            if (current <= 0) return false;

            if (Interlocked.CompareExchange(ref _available, current - 1, current) == current)
                return true;
        }
    }

    public void Add(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        Interlocked.Add(ref _available, count);
    }
}

public sealed class IdGenerator
{
    private long _last;

    public long Next() => Interlocked.Increment(ref _last);

    public long Reserve(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        return Interlocked.Add(ref _last, count) - count + 1;
    }
}
