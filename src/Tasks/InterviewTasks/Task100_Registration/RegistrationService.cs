namespace Tasks.InterviewTasks.Task100_Registration;

// ============================================================================
// Задача 100: регистрация пользователя
// ============================================================================
//
// Контекст. Сервис регистрирует пользователя по email и паролю: проверяет
// данные, сохраняет пользователя и отправляет приветственное письмо.
// Задача выглядит простой. Проверяют, в каком порядке ты делаешь побочные
// эффекты и что считаешь ошибкой.
//
// Требования:
//   1. Email нормализуется: Trim + ToLowerInvariant. Дальше везде (проверка,
//      сохранение, письмо) используется нормализованный email.
//   2. Email корректный, если в нём ровно один '@', часть до '@' не пустая,
//      а в части после '@' есть '.', и она не начинается и не заканчивается
//      точкой. Иначе (и для null) -> InvalidEmail.
//   3. Пароль: не короче 8 символов, есть хотя бы одна буква и одна цифра.
//      Иначе (и для null) -> WeakPassword.
//   4. Порядок проверок: email, пароль, занятость email. Если данные
//      некорректны, репозиторий не вызывается.
//   5. Email уже занят (EmailExists) -> EmailTaken, ничего не сохраняется.
//   6. В репозиторий сохраняется хэш пароля (IPasswordHasher), а не пароль.
//   7. Два пользователя могут регистрироваться одновременно с одним email:
//      оба пройдут проверку EmailExists. База защищена уникальным индексом,
//      и Add бросает DuplicateEmailException -> EmailTaken.
//      Любая другая ошибка Add пробрасывается наружу.
//   8. Письмо отправляется только после успешного Add. Если отправка
//      упала, пользователь всё равно зарегистрирован ->
//      RegisteredWithoutEmail. Успех -> Registered.
//   9. Зависимость null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Регистр в email важен? Что делать,
//     если письмо не ушло? Нужно ли подтверждение email?)
//   • Почему проверка EmailExists не защищает от дубликатов?
//   • Что хуже: письмо без пользователя или пользователь без письма?
//   • Почему ошибку отправки письма нельзя пробросить наружу?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task100"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Проверки email и пароля — обычные приватные статические методы.
//   2. catch (DuplicateEmailException) вокруг Add.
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
    public RegistrationService(IUserRepository users, IPasswordHasher hasher, IEmailSender email)
    {
        throw new NotImplementedException();
    }

    public Task<RegistrationStatus> RegisterAsync(string email, string password)
    {
        throw new NotImplementedException();
    }
}
