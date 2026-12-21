namespace Tasks.Task25_MaxTracker;

// ============================================================================
// Задача 25: максимум без lock (Compare-And-Swap)
// ============================================================================
//
// Контекст. Метрика "самый долгий запрос": много потоков сообщают длительности,
// нужно хранить наибольшую.
//
// Требования:
//   1. Max — наибольшее из переданных значений; пока значений не было —
//      long.MinValue.
//   2. Report возвращает true, если value строго больше прежнего максимума и
//      стало новым максимумом.
//   3. Потокобезопасность без lock.
//
// Подумай, прежде чем писать:
//   • Почему "if (value > _max) _max = value;" — гонка? Приведи пример
//     с двумя потоками.
//   • Что делает Interlocked.CompareExchange и что он возвращает?
//   • Что делать, если обмен не удался?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task25"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Прочитай текущее значение, сравни, попробуй заменить его через
//      CompareExchange; не вышло — повтори с новым значением.
// ============================================================================

public sealed class MaxTracker
{
    private long _max = long.MinValue;
    public long Max => Interlocked.Read(ref _max);

    public bool Report(long value)
    {
        var old = Interlocked.Read(ref _max);
        var current = Interlocked.CompareExchange(ref _max, value, _max);
        return current > old;
    } 
}
