namespace Tasks.InterviewTasks.Task110_PasswordReset.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 110. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Сколько живёт токен и сколько раз его можно использовать?
//   • Нужно ли отзывать старые токены при новом запросе и после смены пароля?
//   • Есть ли ограничение частоты запросов (иначе через нас можно
//     заспамить чужой ящик)?
//   • Нужно ли разлогинить пользователя на всех устройствах после смены?
//
// Утечка через ответ. Если на неизвестный email ответить «нет такого
// пользователя», любой узнает, зарегистрирован ли человек на сайте.
// Поэтому для неизвестного email метод молча завершается. В идеале и по
// времени ответа не должно быть разницы: письмо отправляют из очереди,
// а не в запросе. Это хороший пункт для обсуждения.
//
// Порядок проверок в ResetAsync:
//   1. Длина пароля. Бесплатно и не тратит токен: если сначала потратить
//      токен, пользователь с коротким паролем потеряет ссылку.
//   2. Поиск токена и срок. Срок проверяется как now >= ExpiresAt: ровно
//      в момент истечения токен уже недействителен.
//   3. TryConsume. Атомарная операция хранилища (UPDATE ... WHERE used = 0
//      и проверка числа строк). Отдельные «проверить used» и «записать
//      used» дали бы гонку: два запроса оба увидят used = false.
//   4. Смена пароля.
//
// Токен тратится до смены пароля. Так два параллельных запроса не сменят
// пароль дважды. Цена: если SetPassword упадёт, токен уже потрачен
// и пользователю придётся запросить новый. Это безопасный вариант:
// лишний запрос письма лучше, чем повторно используемый токен.
//
// Что обычно спрашивают дальше:
//   • Хранить в базе не сам токен, а его хэш: утечка базы не даст
//     сбросить чужие пароли.
//   • Токен должен быть криптографически случайным
//     (RandomNumberGenerator), а не Guid или Random.
//   • Ограничение частоты: не больше N писем на email в час.
//   • После смены пароля — отозвать сессии и остальные токены.
// ============================================================================

public sealed record UserAccount(long Id, string Email);

public sealed record ResetToken(string Value, long UserId, DateTimeOffset ExpiresAt);

public interface IUserDirectory
{
    Task<UserAccount?> FindByEmail(string normalizedEmail, CancellationToken cancellationToken);
    Task SetPassword(long userId, string newPassword, CancellationToken cancellationToken);
}

public interface IResetTokenStore
{
    Task Save(ResetToken token, CancellationToken cancellationToken);
    Task<ResetToken?> Find(string token, CancellationToken cancellationToken);

    /// <summary>Атомарно помечает токен использованным. false, если он уже был использован.</summary>
    Task<bool> TryConsume(string token, CancellationToken cancellationToken);
}

public interface IResetEmailSender
{
    Task Send(string email, string token, CancellationToken cancellationToken);
}

public interface ITokenGenerator
{
    string NewToken();
}

public enum ResetResult
{
    Success,
    InvalidToken,
    Expired,
    WeakPassword,
}

public class PasswordResetService
{
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);
    public const int MinPasswordLength = 8;

    private readonly IUserDirectory _users;
    private readonly IResetTokenStore _tokens;
    private readonly IResetEmailSender _email;
    private readonly ITokenGenerator _generator;
    private readonly TimeProvider _time;

    public PasswordResetService(
        IUserDirectory users,
        IResetTokenStore tokens,
        IResetEmailSender email,
        ITokenGenerator generator,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(generator);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _users = users;
        _tokens = tokens;
        _email = email;
        _generator = generator;
        _time = timeProvider;
    }

    public async Task RequestResetAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = (email ?? "").Trim().ToLowerInvariant();
        if (normalized.Length == 0)
            throw new ArgumentException("Email is required.", nameof(email));

        var user = await _users.FindByEmail(normalized, cancellationToken);
        if (user is null)
            return; // Молча: не раскрываем, есть ли такой пользователь.

        var token = new ResetToken(_generator.NewToken(), user.Id, _time.GetUtcNow() + TokenLifetime);
        await _tokens.Save(token, cancellationToken);
        await _email.Send(user.Email, token.Value, cancellationToken);
    }

    public async Task<ResetResult> ResetAsync(string token, string newPassword, CancellationToken cancellationToken = default)
    {
        if (newPassword is null || newPassword.Length < MinPasswordLength)
            return ResetResult.WeakPassword;

        if (string.IsNullOrEmpty(token))
            return ResetResult.InvalidToken;

        var stored = await _tokens.Find(token, cancellationToken);
        if (stored is null)
            return ResetResult.InvalidToken;

        if (_time.GetUtcNow() >= stored.ExpiresAt)
            return ResetResult.Expired;

        if (!await _tokens.TryConsume(token, cancellationToken))
            return ResetResult.InvalidToken;

        await _users.SetPassword(stored.UserId, newPassword, cancellationToken);
        return ResetResult.Success;
    }
}
