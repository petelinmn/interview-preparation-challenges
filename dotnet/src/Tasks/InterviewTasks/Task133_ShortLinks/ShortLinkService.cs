namespace Tasks.InterviewTasks.Task133_ShortLinks;

// ============================================================================
// Задача 133: сервис коротких ссылок
// ============================================================================
//
// Контекст. Сервис превращает длинную ссылку в короткий код и по коду
// отдаёт исходную ссылку для редиректа.
//
// Требования (CreateAsync):
//   1. url — абсолютная ссылка со схемой http или https, иначе
//      ArgumentException. Пробелы по краям обрезаются.
//   2. ttl (необязательный): null — ссылка бессрочная; ttl <= 0 ->
//      ArgumentOutOfRangeException. ExpiresAt = «сейчас» + ttl.
//   3. Код — generator.Next(CodeLength). Код может занят: TryAddAsync
//      вернёт false. Тогда берётся новый код, максимум MaxAttempts попыток
//      всего. Если все заняты — InvalidOperationException.
//   4. Возвращается сохранённая ссылка (ShortLink).
//
// Требования (ResolveAsync):
//   5. code пустой -> ArgumentException.
//   6. Неизвестный код -> null. Просроченная ссылка (сейчас >= ExpiresAt)
//      -> null. Счётчик кликов в этих случаях не трогаем.
//   7. Для живой ссылки увеличиваем счётчик (IncrementClicksAsync) и
//      возвращаем URL. Ошибка счётчика не должна ломать редирект:
//      исключение игнорируется (кроме отмены — OperationCanceledException
//      пробрасывается).
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Одинаковые ссылки получают один
//     код или разные? Можно ли выбрать свой код? Сколько ссылок в день?)
//   • Почему коллизию решает база (TryAdd), а не «проверить, затем записать»?
//   • Почему счётчик кликов не должен ронять редирект? Где его считать
//     на большой нагрузке?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task133_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Uri.TryCreate(url, UriKind.Absolute, out var uri) и проверка Scheme.
//   2. Цикл for по попыткам: сгенерировать, TryAdd, при успехе вернуть.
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

    public ShortLinkService(ILinkStore store, ICodeGenerator generator, TimeProvider timeProvider)
    {
        throw new NotImplementedException();
    }

    public Task<ShortLink> CreateAsync(string url, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<string?> ResolveAsync(string code, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
