namespace Tasks.Task20_Debouncer;

// ============================================================================
// Задача 20: асинхронный debounce
// ============================================================================
//
// Контекст. Пользователь печатает в строке поиска. Слать запрос на каждую
// букву незачем: ждём паузу и выполняем только последнее действие.
//
// Требования:
//   1. DebounceAsync откладывает action на delay. Новый вызов до истечения
//      паузы отменяет предыдущий и начинает отсчёт заново.
//   2. Задача вызова даёт true, если его action выполнен, и false, если его
//      вытеснил более новый вызов или Cancel (action не вызывается).
//   3. Уже запущенный action новые вызовы не отменяют.
//   4. Исключение из action получает тот, чей action выполнялся.
//   5. Cancel отменяет ожидающий вызов; если ждать некого — ничего не делает.
//   6. Класс потокобезопасен: из одновременных вызовов выполнится ровно один.
//   7. delay <= 0 -> ArgumentOutOfRangeException; action == null ->
//      ArgumentNullException.
//
// Пауза делается через delayAsync, если он передан, иначе через Task.Delay.
//
// Подумай, прежде чем писать:
//   • Как прервать уже начатую паузу?
//   • Что если пауза закончилась, а в этот же момент пришёл новый вызов?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task20"
//
// Подсказки, если застрянешь (читай по одной):
//   1. На каждый вызов свой CancellationTokenSource, в поле — последний.
//   2. После паузы ещё раз под lock проверь, что ты всё ещё последний.
// ============================================================================

public sealed class Debouncer
{
    public Debouncer(TimeSpan delay, Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        throw new NotImplementedException();
    }

    public Task<bool> DebounceAsync(Func<Task> action)
    {
        throw new NotImplementedException();
    }

    public void Cancel() => throw new NotImplementedException();
}
