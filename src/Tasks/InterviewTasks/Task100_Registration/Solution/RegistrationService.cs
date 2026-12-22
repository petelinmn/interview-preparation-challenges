namespace Tasks.InterviewTasks.Task100_Registration.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 100. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Различаем ли регистр в email? (Почти всегда нет — нормализуем.)
//   • Что делать, если письмо не ушло? Повторять? Через очередь?
//   • Какие требования к паролю? Кто их задаёт?
//   • Нужно ли подтверждение email перед активацией аккаунта?
//
// Порядок проверок: сначала дешёвые проверки в памяти, потом поход
// в базу. Некорректный запрос не должен стоить запроса к базе.
//
// Check-then-act. EmailExists и Add — два отдельных вызова. Между ними
// другой запрос может зарегистрировать тот же email. Проверка нужна для
// понятного ответа в обычном случае, но защищает от дубликатов только
// уникальный индекс в базе. Его нарушение превращаем в EmailTaken.
//
// Порядок побочных эффектов: сначала сохраняем, потом шлём письмо.
// Письмо без пользователя хуже (человек получил приветствие, а войти
// не может), и его нельзя отозвать. Пользователь без письма — терпимо:
// письмо можно переотправить.
//
// Ошибка письма не пробрасывается: пользователь уже создан. Если бросить
// исключение, клиент решит, что регистрация не удалась, и попробует снова —
// и получит EmailTaken.
//
// Что обычно спрашивают дальше:
//   • Надёжная отправка письма: outbox (задача 107) — запись «отправить
//     письмо» в той же транзакции, что и пользователь.
//   • Валидация email регулярным выражением или MailAddress.TryCreate:
//     плюсы и минусы.
//   • Медленный хэшер (bcrypt/argon2) и почему он должен быть медленным.
// ============================================================================

public sealed record User(string Email, string PasswordHash);

public interface IUserRepository
{
    Task<bool> EmailExists(string email);

    Task Add(User user);
}

public interface IPasswordHasher
{
    string Hash(string password);
}

public interface IEmailSender
{
    Task SendWelcome(string email);
}

public class DuplicateEmailException : Exception;

public enum RegistrationStatus
{
    Registered,
    RegisteredWithoutEmail,
    InvalidEmail,
    WeakPassword,
    EmailTaken,
}

public class RegistrationService
{
    private const int MinPasswordLength = 8;

    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly IEmailSender _email;

    public RegistrationService(IUserRepository users, IPasswordHasher hasher, IEmailSender email)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(hasher);
        ArgumentNullException.ThrowIfNull(email);

        _users = users;
        _hasher = hasher;
        _email = email;
    }

    public async Task<RegistrationStatus> RegisterAsync(string email, string password)
    {
        var normalized = email?.Trim().ToLowerInvariant();
        if (normalized is null || !IsValidEmail(normalized))
            return RegistrationStatus.InvalidEmail;

        if (!IsStrongPassword(password))
            return RegistrationStatus.WeakPassword;

        if (await _users.EmailExists(normalized))
            return RegistrationStatus.EmailTaken;

        try
        {
            await _users.Add(new User(normalized, _hasher.Hash(password)));
        }
        catch (DuplicateEmailException)
        {
            // Кто-то успел между EmailExists и Add.
            return RegistrationStatus.EmailTaken;
        }

        try
        {
            await _email.SendWelcome(normalized);
            return RegistrationStatus.Registered;
        }
        catch (Exception)
        {
            // Пользователь уже создан. В реальном коде — лог и повтор позже.
            return RegistrationStatus.RegisteredWithoutEmail;
        }
    }

    private static bool IsValidEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0 || at != email.LastIndexOf('@'))
            return false;

        var domain = email[(at + 1)..];
        return domain.Contains('.') && !domain.StartsWith('.') && !domain.EndsWith('.');
    }

    private static bool IsStrongPassword(string? password) =>
        password is { Length: >= MinPasswordLength }
        && password.Any(char.IsLetter)
        && password.Any(char.IsDigit);
}
