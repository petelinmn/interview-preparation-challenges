namespace Tasks.InterviewTasks.Task111_LoginLockout;

// ============================================================================
// Задача 111: блокировка входа после неудачных попыток
// ============================================================================
//
// Контекст. На форму входа идёт перебор паролей. Нужно защитить аккаунты:
// после нескольких неудачных попыток подряд вход временно блокируется.
// Сервис один, состояние можно держать в памяти.
//
// Требования:
//   1. LoginAsync(login, password) проверяет пароль через IPasswordChecker.
//      Логин сравнивается без учёта регистра и пробелов по краям
//      ("  Ann " и "ann" — один аккаунт). Пустой логин -> ArgumentException.
//   2. Неудачной попыткой считается ответ checker'а false. Если за последние
//      Window набралось MaxFailures неудач, аккаунт блокируется на
//      LockDuration, считая от последней неудачи.
//   3. Пока аккаунт заблокирован, LoginAsync возвращает Locked и checker
//      не вызывает: даже верный пароль не проверяется.
//   4. Неудачи старше Window не считаются: 4 неудачи, пауза больше Window,
//      ещё одна неудача — блокировки нет.
//   5. Успешный вход сбрасывает счётчик неудач.
//   6. Исключение checker'а пробрасывается и неудачей не считается.
//   7. Метод вызывается из многих потоков одновременно. Состояние
//      не должно ломаться, а записи об успешно вошедших не должны копиться
//      (свойство TrackedLogins — сколько логинов сейчас в памяти).
//   8. Время берётся только из TimeProvider.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Блокировать аккаунт или IP?
//     Что, если злоумышленник специально блокирует чужие аккаунты? Сервис
//     один или их несколько за балансировщиком?)
//   • Как хранить неудачи, чтобы старые «выпадали» из окна?
//   • Что будет с памятью, если перебирать миллион несуществующих логинов?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task111"
//
// Подсказки, если застрянешь (читай по одной):
//   1. На каждый логин: очередь времён неудач и «заблокирован до».
//   2. Перед проверкой выкинь из очереди всё, что старше now - Window.
//   3. Один общий lock — нормально: внутри только работа с памятью,
//      а checker вызывается вне lock.
// ============================================================================

public interface IPasswordChecker
{
    Task<bool> Check(string login, string password, CancellationToken cancellationToken);
}

public enum LoginResult
{
    Success,
    WrongPassword,
    Locked,
}

public class LoginThrottle
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    public LoginThrottle(IPasswordChecker checker, TimeProvider timeProvider)
    {
        throw new NotImplementedException();
    }

    public int TrackedLogins => throw new NotImplementedException();

    public Task<LoginResult> LoginAsync(string login, string password, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
