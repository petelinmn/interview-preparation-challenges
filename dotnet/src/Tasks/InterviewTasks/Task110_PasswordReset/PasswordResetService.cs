namespace Tasks.InterviewTasks.Task110_PasswordReset;

// ============================================================================
// Задача 110: сброс пароля по ссылке из письма
// ============================================================================
//
// Контекст. Пользователь забыл пароль. Он вводит email, получает письмо
// со ссылкой, в ссылке одноразовый токен. По токену он задаёт новый пароль.
// Это одна из самых атакуемых функций сайта, поэтому мелочи важны.
//
// Требования:
//   1. RequestResetAsync(email): email обрезается по краям и приводится
//      к нижнему регистру. Пустой -> ArgumentException.
//   2. Пользователя с таким email нет -> метод просто завершается: без
//      исключения, без токена и без письма. Снаружи нельзя отличить
//      «такого email нет» от «письмо отправлено».
//   3. Пользователь есть -> новый токен из ITokenGenerator сохраняется
//      со сроком now + TokenLifetime, затем на email пользователя
//      отправляется письмо с этим токеном. Ошибка отправки письма
//      пробрасывается наружу.
//   4. ResetAsync(token, newPassword):
//        • пароль короче MinPasswordLength -> WeakPassword, токен при этом
//          не тратится (пользователь исправит пароль и попробует снова);
//        • токена нет -> InvalidToken;
//        • now >= ExpiresAt -> Expired;
//        • токен уже использован -> InvalidToken. Два одновременных запроса
//          с одним токеном не должны оба сменить пароль: используй
//          TryConsume, он атомарный;
//        • иначе пароль меняется -> Success.
//   5. Время берётся только из TimeProvider.
//   6. Зависимость null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Сколько живёт токен? Что с
//     остальными токенами пользователя после смены пароля? Нужно ли
//     ограничивать частоту запросов на один email?)
//   • Почему ответ «такого email нет» — утечка данных?
//   • Где гонка, если сначала проверить «токен не использован», а потом
//     отдельно пометить его использованным?
//   • Что лучше: потратить токен и потом сменить пароль или наоборот?
//     Что будет, если смена пароля упадёт?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task110"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Проверки в ResetAsync идут от дешёвых к дорогим: длина пароля,
//      поиск токена, срок, TryConsume, смена пароля.
//   2. TryConsume вернул false -> кто-то успел раньше.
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

    public PasswordResetService(
        IUserDirectory users,
        IResetTokenStore tokens,
        IResetEmailSender email,
        ITokenGenerator generator,
        TimeProvider timeProvider)
    {
        throw new NotImplementedException();
    }

    public Task RequestResetAsync(string email, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<ResetResult> ResetAsync(string token, string newPassword, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
