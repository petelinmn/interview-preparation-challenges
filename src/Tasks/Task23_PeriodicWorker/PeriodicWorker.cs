namespace Tasks.Task23_PeriodicWorker;

// ============================================================================
// Задача 23: периодическая фоновая задача с корректной остановкой
// ============================================================================
//
// Контекст. Раз в interval нужно чистить кэш или отправлять метрики. При
// остановке приложения нельзя бросить работу на полпути.
//
// Требования:
//   1. Start запускает work сразу, дальше — через interval после ЗАВЕРШЕНИЯ
//      предыдущего запуска. Запуски не накладываются. Start не блокирует.
//   2. Исключение из work не останавливает цикл и передаётся в onError.
//   3. StopAsync отменяет токен work, прерывает паузу и завершается, только
//      когда текущий запуск закончился.
//   4. StopAsync можно вызывать повторно и без Start.
//   5. Повторный Start или Start после StopAsync -> InvalidOperationException.
//   6. work == null -> ArgumentNullException; interval <= 0 ->
//      ArgumentOutOfRangeException.
//
// Пауза делается через delayAsync, если он передан, иначе через Task.Delay.
//
// Подумай, прежде чем писать:
//   • Чем плох System.Threading.Timer с async-лямбдой?
//   • Чем опасен async void?
//   • Почему задачу цикла нужно сохранить в поле?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task23"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Цикл while внутри Task.Run, один CancellationTokenSource на воркер.
//   2. StopAsync: отменить токен и вернуть задачу цикла.
// ============================================================================

public sealed class PeriodicWorker
{
    public PeriodicWorker(
        Func<CancellationToken, Task> work,
        TimeSpan interval,
        Action<Exception>? onError = null,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        throw new NotImplementedException();
    }

    public void Start() => throw new NotImplementedException();

    public Task StopAsync() => throw new NotImplementedException();
}
