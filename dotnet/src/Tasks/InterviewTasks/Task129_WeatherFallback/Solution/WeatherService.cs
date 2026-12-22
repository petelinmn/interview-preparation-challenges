using System.Collections.Concurrent;

namespace Tasks.InterviewTasks.Task129_WeatherFallback.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 129. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Насколько старые данные допустимы? Для погоды час — нормально,
//     для курса валют — нет.
//   • Показывать ли пользователю, что данные старые? Для этого
//     и есть IsStale: интерфейс может написать «обновлено час назад».
//   • Провайдер платный? Тогда вызывать его на каждый запрос дорого,
//     и нужен обычный кэш с TTL (задача 99) или stale-while-revalidate
//     (задача 109).
//
// Отличие от кэша. Кэш отвечает из памяти и ходит к провайдеру, когда
// значение протухло. Здесь наоборот: всегда идём к провайдеру, а память —
// только запасной вариант на случай сбоя. Свежесть важнее нагрузки.
//
// Таймаут. Связанный токен с CancelAfter + WaitAsync: даже если провайдер
// не слушает токен, мы перестаём ждать вовремя. Когда наш таймаут
// сработал, причина в исключении — TimeoutException, а не
// OperationCanceledException: так понятнее в логах, и вызывающий
// не спутает её с собственной отменой.
//
// Отмена вызывающим проходит мимо catch благодаря фильтру when
// (!cancellationToken.IsCancellationRequested). Запасное значение тут
// не нужно: запрос никому уже не интересен.
//
// Потокобезопасность. ConcurrentDictionary для последних значений.
// Запись — простое присваивание индексатора. Если два запроса одновременно
// получили значение, победит последний, и это нормально: оба свежие.
//
// Граница: now - ObservedAt <= MaxStaleness. Значение ровно часовой
// давности ещё показываем.
//
// Что обычно спрашивают дальше:
//   • Circuit breaker (задача 19): если провайдер лежит, не ждать таймаут
//     на каждом запросе, а сразу отдавать запасное значение.
//   • Ограничить размер словаря (городов может быть много).
//   • Готовое решение — Polly: Timeout + Fallback.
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

    private readonly IWeatherProvider _provider;
    private readonly TimeProvider _time;
    private readonly TimeSpan _timeout;
    private readonly ConcurrentDictionary<string, WeatherResult> _lastKnown = new();

    public WeatherService(IWeatherProvider provider, TimeProvider timeProvider, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(timeProvider);
        if (timeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(timeout));

        _provider = provider;
        _time = timeProvider;
        _timeout = timeout;
    }

    public async Task<WeatherResult> GetAsync(string city, CancellationToken cancellationToken = default)
    {
        var key = (city ?? "").Trim().ToLowerInvariant();
        if (key.Length == 0)
            throw new ArgumentException("City is required.", nameof(city));

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);

        try
        {
            var temperature = await _provider.GetTemperature(key, timeout.Token).WaitAsync(timeout.Token);
            var fresh = new WeatherResult(temperature, _time.GetUtcNow(), IsStale: false);
            _lastKnown[key] = fresh;
            return fresh;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            var cause = ex is OperationCanceledException && timeout.IsCancellationRequested
                ? new TimeoutException($"Weather provider did not answer in {_timeout}.", ex)
                : ex;

            if (_lastKnown.TryGetValue(key, out var last) && _time.GetUtcNow() - last.ObservedAt <= MaxStaleness)
                return last with { IsStale = true };

            throw new WeatherUnavailableException(key, cause);
        }
    }
}
