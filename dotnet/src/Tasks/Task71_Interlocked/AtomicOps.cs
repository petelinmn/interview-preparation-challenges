namespace Tasks.Task71_Interlocked;

// ============================================================================
// Задача 71: Атомарные операции без lock (Interlocked)
// ============================================================================
//
// Ознакомительная задача: Interlocked.Increment/Add/CompareExchange и
// Volatile. Никаких lock в решении.
//
// OnceFlag — «сделать ровно один раз»:
//   TrySet() возвращает true ТОЛЬКО первому вызвавшему, всем остальным —
//   false, даже при гонке сотни потоков. IsSet — уже ли поднят флаг.
//
// Stock — запас на складе:
//   new Stock(initial); Available — сколько осталось.
//   TryTake() уменьшает запас на 1 и возвращает true, но только если запас
//   был > 0. Запас НИКОГДА не уходит в минус, сколько бы потоков ни
//   конкурировало. Add(n) увеличивает запас (n < 0 -> ArgumentOutOfRange).
//
// IdGenerator — генератор номеров:
//   Next() — 1, 2, 3, ... без повторов и пропусков при любом числе потоков.
//   Reserve(count) — резервирует count подряд идущих номеров и возвращает
//   ПЕРВЫЙ из них (count <= 0 -> ArgumentOutOfRange). Диапазоны разных
//   вызовов не пересекаются.
//
// Подумай, прежде чем писать:
//   • Почему `if (x > 0) x--;` небезопасно, а Interlocked.Decrement в «чистом»
//     виде не подходит для TryTake (он не умеет «только если > 0»)?
//   • Как устроен CAS-цикл: прочитать, посчитать, CompareExchange, повторить?
//   • Зачем Volatile.Read, если есть Interlocked?
//   • Какие операции Interlocked возвращают старое значение, а какие новое?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task71_"
// ============================================================================

public sealed class OnceFlag
{
    public bool IsSet => throw new NotImplementedException();

    public bool TrySet() => throw new NotImplementedException();
}

public sealed class Stock
{
    public Stock(int initial) => throw new NotImplementedException();

    public int Available => throw new NotImplementedException();

    public bool TryTake() => throw new NotImplementedException();

    public void Add(int count) => throw new NotImplementedException();
}

public sealed class IdGenerator
{
    public long Next() => throw new NotImplementedException();

    public long Reserve(int count) => throw new NotImplementedException();
}
