using System.Security.Cryptography;

namespace Tasks.CodeReview.Task160_SessionStore.Solution;

// Замечания к исходному коду:
//   1. new Random(42) выдаёт одну и ту же последовательность: чужой токен
//      можно вычислить. Для секретов только RandomNumberGenerator.
//   2. DateTime.Now: локальное время (переходы на летнее) и нетестируемость.
//   3. Граница: ровно через Lifetime сессия уже просрочена.
//   4. Склейка строк даёт коллизии; сравнивай record целиком.
//   5. Has учитывает просроченные сессии.
//   6. Dictionary без синхронизации в общем сервисе.

public sealed record User(string Tenant, string Name);

public sealed class SessionStore(TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, (User User, DateTimeOffset Expires)> _sessions = new();

    public int Count
    {
        get { lock (_lock) return _sessions.Count; }
    }

    public string Create(User user)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        lock (_lock) _sessions[token] = (user, time.GetUtcNow() + Lifetime);
        return token;
    }

    public User? GetUser(string token)
    {
        lock (_lock)
            return _sessions.TryGetValue(token, out var session) && session.Expires > time.GetUtcNow()
                ? session.User
                : null;
    }

    public bool Has(string tenant, string name)
    {
        var user = new User(tenant, name);
        var now = time.GetUtcNow();
        lock (_lock) return _sessions.Values.Any(s => s.User == user && s.Expires > now);
    }

    public void Cleanup()
    {
        var now = time.GetUtcNow();
        lock (_lock)
        {
            // Remove во время перечисления Dictionary разрешён с .NET Core 3.0.
            foreach (var (token, session) in _sessions)
                if (session.Expires <= now)
                    _sessions.Remove(token);
        }
    }
}
