using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace Tasks.Task13_RequestCounter.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 13. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Почему _count++ не потокобезопасен: это три шага — прочитать, прибавить,
// записать. Два потока читают 5, оба пишут 6 — одно увеличение потеряно.
//
// Почему ConcurrentDictionary сам по себе не спасает: dict[key]++ — это
// dict[key] = dict[key] + 1, т.е. отдельные чтение и запись. Каждая из них
// потокобезопасна, а вместе — нет. Та же гонка.
//
// Три корректных варианта:
//   1. Dictionary + lock. Просто и правильно. Под очень большой нагрузкой
//      все потоки встают в очередь на один lock.
//   2. ConcurrentDictionary.AddOrUpdate(key, 1, (_, v) => v + 1).
//      Внутри — CAS-цикл: при конфликте делегат вызывается повторно.
//      Корректно, но на каждый инкремент — вызов делегата.
//   3. (здесь) ConcurrentDictionary<string, StrongBox<long>> +
//      Interlocked.Increment. Словарь меняется, только когда появляется
//      НОВЫЙ эндпоинт (редко). Дальше потоки увеличивают счётчик атомарной
//      инструкцией процессора, без блокировок. Самый быстрый вариант.
//      StrongBox<long> — просто класс с полем Value, чтобы на long можно
//      было взять ref для Interlocked.
//
// Snapshot и Total: по каждому счётчику значение точное (Interlocked.Read),
// но снимок в целом не атомарный — пока мы обходим словарь, другие потоки
// продолжают считать. Для метрик это нормально. Если нужен строго
// согласованный снимок — вариант 1 с lock'ом.
//
// Interlocked.Read: на 32-битной платформе чтение long — две инструкции,
// и можно прочитать "половину старого, половину нового" значения.
// На x64 чтение выровненного long атомарно, но Interlocked.Read
// корректен везде и заодно не даёт компилятору закэшировать значение.
//
// В реальном проекте — System.Diagnostics.Metrics.Counter<long>
// и OpenTelemetry, а не самописный счётчик.
// ============================================================================

public sealed class RequestCounter
{
    private readonly ConcurrentDictionary<string, StrongBox<long>> _counters =
        new(StringComparer.OrdinalIgnoreCase);

    public long Total => _counters.Values.Sum(box => Interlocked.Read(ref box.Value));

    public void Increment(string endpoint)
    {
        ArgumentNullException.ThrowIfNull(endpoint);

        // GetOrAdd может создать лишний StrongBox при гонке, но в словарь
        // попадёт ровно один, и все потоки получат именно его.
        var box = _counters.GetOrAdd(endpoint, static _ => new StrongBox<long>());
        Interlocked.Increment(ref box.Value);
    }

    public long Get(string endpoint)
    {
        ArgumentNullException.ThrowIfNull(endpoint);

        return _counters.TryGetValue(endpoint, out var box)
            ? Interlocked.Read(ref box.Value)
            : 0;
    }

    public IReadOnlyDictionary<string, long> Snapshot()
    {
        var copy = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var (endpoint, box) in _counters)
            copy[endpoint] = Interlocked.Read(ref box.Value);
        return copy;
    }
}
