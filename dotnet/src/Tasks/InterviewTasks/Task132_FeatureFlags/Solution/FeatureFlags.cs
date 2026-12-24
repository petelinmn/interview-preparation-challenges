namespace Tasks.InterviewTasks.Task132_FeatureFlags.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 132. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Допустима ли устаревшая конфигурация при сбое? (Обычно да: лучше
//     старый флаг, чем ошибка на каждой странице.)
//   • Где хранится решение для пользователя: считать на лету по хешу или
//     сохранять? Хеш не требует хранилища и даёт стабильность.
//
// Разбор.
//   • Один общий запрос. Под lock смотрим: кэш свежий? идёт ли загрузка?
//     Если нет — создаём задачу загрузки и кладём её в поле. Остальные
//     берут ту же задачу. Это защита от «лавины» на просроченном кэше.
//   • Загрузка стартует с await Task.Yield(): задача записывается в поле
//     под lock до того, как её продолжение попытается очистить поле.
//     Без этого синхронно завершившийся источник очистил бы поле раньше,
//     чем мы его записали.
//   • Источник вызывается с CancellationToken.None. Если бы он получил
//     токен первого вызывающего, его отмена оборвала бы загрузку для всех.
//     Свою отмену каждый ожидающий получает через WaitAsync(ct).
//   • Сбой. При ошибке не обновляем момент загрузки: следующий вопрос
//     сразу пробует снова. Но пока есть старая конфигурация — отвечаем по ней.
//   • Корзина. string.GetHashCode в .NET рандомизирован на каждый запуск
//     процесса, поэтому после перезапуска пользователи «перетасовались» бы.
//     Нужна детерминированная функция: FNV-1a по байтам. В строку входит
//     имя флага, иначе одни и те же 10% пользователей получали бы все
//     эксперименты сразу.
//
// Что обычно спрашивают дальше:
//   • Как доставлять изменения без опроса (подписка, push)?
//   • Как логировать, по какой причине пользователь получил флаг?
// ============================================================================

public sealed record FlagConfig(bool Enabled, int Percent, IReadOnlyCollection<long> AllowList);

public interface IFlagSource
{
    Task<IReadOnlyDictionary<string, FlagConfig>> LoadAsync(CancellationToken ct);
}

public class FeatureFlags
{
    private readonly IFlagSource _source;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _ttl;
    private readonly object _sync = new();

    private IReadOnlyDictionary<string, FlagConfig>? _config;
    private DateTimeOffset _loadedAt;
    private Task<IReadOnlyDictionary<string, FlagConfig>>? _loading;

    public FeatureFlags(IFlagSource source, TimeProvider timeProvider, TimeSpan? ttl = null)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _ttl = ttl ?? TimeSpan.FromSeconds(30);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(_ttl, TimeSpan.Zero);
    }

    public async Task<bool> IsEnabledAsync(string flag, long userId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(flag);

        var config = await GetConfigAsync(ct);
        if (!config.TryGetValue(flag, out var settings) || !settings.Enabled)
            return false;
        if (settings.AllowList.Contains(userId))
            return true;
        if (settings.Percent <= 0)
            return false;
        if (settings.Percent >= 100)
            return true;
        return Bucket(flag, userId) < settings.Percent;
    }

    private Task<IReadOnlyDictionary<string, FlagConfig>> GetConfigAsync(CancellationToken ct)
    {
        Task<IReadOnlyDictionary<string, FlagConfig>> loading;
        lock (_sync)
        {
            if (_config is not null && _timeProvider.GetUtcNow() - _loadedAt < _ttl)
                return Task.FromResult(_config);

            loading = _loading ??= LoadAsync();
        }

        return loading.WaitAsync(ct);
    }

    private async Task<IReadOnlyDictionary<string, FlagConfig>> LoadAsync()
    {
        await Task.Yield(); // _loading уже записано под lock
        try
        {
            var fresh = await _source.LoadAsync(CancellationToken.None);
            lock (_sync)
            {
                _config = fresh;
                _loadedAt = _timeProvider.GetUtcNow();
            }

            return fresh;
        }
        catch (Exception)
        {
            lock (_sync)
            {
                if (_config is not null)
                    return _config; // устаревшая конфигурация лучше ошибки
            }

            throw;
        }
        finally
        {
            lock (_sync) _loading = null;
        }
    }

    // FNV-1a: детерминированный хеш (в отличие от string.GetHashCode).
    private static int Bucket(string flag, long userId)
    {
        var hash = 2166136261u;
        foreach (var b in System.Text.Encoding.UTF8.GetBytes($"{flag}:{userId}"))
        {
            hash ^= b;
            hash *= 16777619u;
        }

        return (int)(hash % 100);
    }
}
