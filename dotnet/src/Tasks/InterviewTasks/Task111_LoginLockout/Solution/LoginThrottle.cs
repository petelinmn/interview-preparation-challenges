namespace Tasks.InterviewTasks.Task111_LoginLockout.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 111. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Блокируем аккаунт, IP или пару (аккаунт, IP)? Блокировка аккаунта
//     позволяет злоумышленнику специально запирать чужие аккаунты.
//   • Серверов несколько? Тогда состояние в памяти не годится: нужен
//     общий счётчик (Redis INCR с TTL).
//   • Сообщать ли пользователю, что он заблокирован и до какого времени?
//
// Устройство. На каждый логин хранится очередь времён неудач и время
// окончания блокировки. При каждом обращении из очереди выкидываются
// неудачи старше now - Window (скользящее окно). Пятая неудача в окне
// ставит LockedUntil = now + LockDuration.
//
// lock и await. Внутри lock только работа с памятью. Checker вызывается
// между двумя короткими lock'ами: сначала проверить блокировку, потом
// вызвать checker, потом записать результат. Держать lock на время
// сетевого вызова нельзя: await внутри lock не компилируется, а с
// SemaphoreSlim все входы на сайт выстроились бы в одну очередь.
//
// Следствие: если аккаунт не заблокирован и одновременно пришло 100
// попыток, все 100 дойдут до checker'а. Блокировка сработает после.
// Если нужно строго «не больше 5 проверок», надо резервировать попытку
// до вызова checker'а. Это стоит проговорить на собеседовании.
//
// Память. Запись удаляется при успешном входе и когда в ней не осталось
// ни неудач в окне, ни действующей блокировки. Но если перебирают миллион
// разных логинов, записи успеют накопиться. Поэтому в проде нужна
// периодическая чистка или кэш с вытеснением (MemoryCache со сроком).
//
// Что обычно спрашивают дальше:
//   • Растущая блокировка: 1 мин, 5 мин, 30 мин.
//   • CAPTCHA вместо полной блокировки.
//   • Распределённый вариант на Redis.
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

    private sealed class State
    {
        public readonly Queue<DateTimeOffset> Failures = new();
        public DateTimeOffset LockedUntil = DateTimeOffset.MinValue;
    }

    private readonly IPasswordChecker _checker;
    private readonly TimeProvider _time;
    private readonly Dictionary<string, State> _states = new();
    private readonly object _sync = new();

    public LoginThrottle(IPasswordChecker checker, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(checker);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _checker = checker;
        _time = timeProvider;
    }

    public int TrackedLogins
    {
        get { lock (_sync) return _states.Count; }
    }

    public async Task<LoginResult> LoginAsync(string login, string password, CancellationToken cancellationToken = default)
    {
        var key = (login ?? "").Trim().ToLowerInvariant();
        if (key.Length == 0)
            throw new ArgumentException("Login is required.", nameof(login));

        lock (_sync)
        {
            if (_states.TryGetValue(key, out var state))
            {
                var now = _time.GetUtcNow();
                if (now < state.LockedUntil)
                    return LoginResult.Locked;
                Cleanup(key, state, now);
            }
        }

        // Сетевой вызов — вне lock. Исключение просто летит наружу.
        var ok = await _checker.Check(key, password, cancellationToken);

        lock (_sync)
        {
            if (ok)
            {
                _states.Remove(key);
                return LoginResult.Success;
            }

            var now = _time.GetUtcNow();
            if (!_states.TryGetValue(key, out var state))
                _states[key] = state = new State();

            Trim(state, now);
            state.Failures.Enqueue(now);
            if (state.Failures.Count >= MaxFailures)
            {
                state.LockedUntil = now + LockDuration;
                state.Failures.Clear();
            }
            return LoginResult.WrongPassword;
        }
    }

    private static void Trim(State state, DateTimeOffset now)
    {
        while (state.Failures.Count > 0 && state.Failures.Peek() <= now - Window)
            state.Failures.Dequeue();
    }

    private void Cleanup(string key, State state, DateTimeOffset now)
    {
        Trim(state, now);
        if (state.Failures.Count == 0 && now >= state.LockedUntil)
            _states.Remove(key);
    }
}
