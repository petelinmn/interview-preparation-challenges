namespace Tasks.InterviewTasks.Task129_WeatherFallback;

// ============================================================================
// Задача 129: погода с запасным значением
// ============================================================================
//
// Контекст. На главной странице показывается температура в городе
// пользователя. Данные берутся у внешнего провайдера, а он иногда
// тормозит или падает. Страница не должна ломаться из-за погоды:
// температура часовой давности гораздо лучше, чем ошибка.
//
// Требования:
//   1. GetAsync(city) возвращает WeatherResult. city обрезается и
//      приводится к нижнему регистру, пустой -> ArgumentException.
//   2. Провайдер ответил за timeout -> значение запоминается для города
//      вместе с моментом получения и возвращается с IsStale = false.
//   3. Провайдер упал или не уложился в timeout (может не слушать токен —
//      дольше ждать всё равно нельзя):
//        • есть запомненное значение не старше MaxStaleness
//          (now - ObservedAt <= MaxStaleness) -> вернуть его
//          с IsStale = true;
//        • иначе -> WeatherUnavailableException, причина в InnerException
//          (для таймаута — TimeoutException).
//   4. Неудача не стирает запомненное значение.
//   5. Отмена вызывающим -> OperationCanceledException, а не запасное
//      значение.
//   6. Метод вызывается из многих потоков одновременно.
//   7. Время — из TimeProvider. Зависимость null ->
//      ArgumentNullException, timeout <= 0 ->
//      ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Насколько старые данные можно
//     показать? Нужно ли показывать пользователю, что данные старые?)
//   • Чем это отличается от кэша, как в задаче 99? (Здесь провайдер
//     вызывается всегда, а запомненное — только запасной вариант.)
//   • Как отличить таймаут от отмены вызывающим?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task129"
//
// Подсказки, если застрянешь (читай по одной):
//   1. ConcurrentDictionary<string, WeatherResult> для последних значений.
//   2. Связанный токен + CancelAfter + WaitAsync, как в задаче 113.
//   3. catch (Exception ex) when (!cancellationToken.IsCancellationRequested).
// ============================================================================

public interface IWeatherProvider
{
    Task<double> GetTemperature(string city, CancellationToken cancellationToken);
}

public sealed record WeatherResult(double Temperature, DateTimeOffset ObservedAt, bool IsStale);

public sealed class WeatherUnavailableException(string city, Exception inner)
    : Exception($"Weather for '{city}' is unavailable.", inner)
{
    public string City { get; } = city;
}

public class WeatherService
{
    public static readonly TimeSpan MaxStaleness = TimeSpan.FromHours(1);

    public WeatherService(IWeatherProvider provider, TimeProvider timeProvider, TimeSpan timeout)
    {
        throw new NotImplementedException();
    }

    public Task<WeatherResult> GetAsync(string city, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
