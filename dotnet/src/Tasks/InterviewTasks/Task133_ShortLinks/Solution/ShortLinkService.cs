namespace Tasks.InterviewTasks.Task133_ShortLinks.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 133. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Одна и та же ссылка: один код или каждый раз новый? (Один код
//     требует индекса по хешу URL.)
//   • Откуда код: случайный (коллизии, нужны повторы) или счётчик в base62
//     (без коллизий, но предсказуем)?
//   • Объём: тысячи редиректов в секунду — счётчик кликов нужно копить
//     в памяти и писать пачками (см. задачу 123), а не слать по запросу.
//
// Разбор. Коллизия — нормальное событие, а не ошибка: код короткий, и
// занятых кодов со временем всё больше. Поэтому хранилище отвечает на
// «добавить, если свободно» одной атомарной операцией (INSERT ... ON
// CONFLICT DO NOTHING), а мы повторяем попытку с новым кодом. Проверка
// «не занят ли код» отдельным запросом имела бы гонку.
//
// Клики — побочная метрика. Редирект важнее, поэтому сбой счётчика
// проглатывается (в реальном коде — пишется в лог). Отмену же глотать
// нельзя: если вызывающий отказался ждать, это не сбой счётчика.
//
// Что обычно спрашивают дальше:
//   • Как кэшировать горячие ссылки?
//   • Как удалять просроченные записи?
// ============================================================================

public sealed record ShortLink(string Code, string Url, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt);

public interface ILinkStore
{
    /// <summary>Добавляет ссылку, если код свободен. false — код уже занят.</summary>
    Task<bool> TryAddAsync(ShortLink link, CancellationToken ct);

    Task<ShortLink?> GetAsync(string code, CancellationToken ct);

    Task IncrementClicksAsync(string code, CancellationToken ct);
}

public interface ICodeGenerator
{
    string Next(int length);
}

public class ShortLinkService
{
    public const int CodeLength = 7;
    public const int MaxAttempts = 5;

    private readonly ILinkStore _store;
    private readonly ICodeGenerator _generator;
    private readonly TimeProvider _timeProvider;

    public ShortLinkService(ILinkStore store, ICodeGenerator generator, TimeProvider timeProvider)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _generator = generator ?? throw new ArgumentNullException(nameof(generator));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<ShortLink> CreateAsync(string url, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        var trimmed = url.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Нужна абсолютная ссылка http или https", nameof(url));
        if (ttl is { } t && t <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(ttl));

        var now = _timeProvider.GetUtcNow();
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var link = new ShortLink(_generator.Next(CodeLength), trimmed, now, now + ttl);
            if (await _store.TryAddAsync(link, ct))
                return link;
        }

        throw new InvalidOperationException("Не удалось подобрать свободный код");
    }

    public async Task<string?> ResolveAsync(string code, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var link = await _store.GetAsync(code, ct);
        if (link is null)
            return null;
        if (link.ExpiresAt is { } expires && _timeProvider.GetUtcNow() >= expires)
            return null;

        try
        {
            await _store.IncrementClicksAsync(code, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // Счётчик — побочная метрика: редирект важнее.
        }

        return link.Url;
    }
}
