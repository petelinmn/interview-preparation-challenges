namespace Tasks.CodeReview.Task160_SessionStore;

// ============================================================================
// Задача 160 (code review): сессии пользователей
// ============================================================================
//
// Что должен делать класс:
//   • Create(user) возвращает непредсказуемый токен: 32+ символа, разные
//     экземпляры хранилища не повторяют друг друга.
//   • GetUser(token) возвращает пользователя, пока с создания прошло меньше
//     Lifetime, иначе null. Время берётся из TimeProvider.
//   • Cleanup() удаляет все просроченные сессии и не падает.
//   • Has(tenant, user) — есть ли живая сессия у пользователя организации.
//     Пара ("ab", "c") и пара ("a", "bc") — разные пользователи.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task160_"
// ============================================================================

public sealed record User(string Tenant, string Name);

public sealed class SessionStore(TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private readonly Dictionary<string, (User User, DateTime Expires)> _sessions = new();
    private readonly Random _random = new(42);

    public int Count => _sessions.Count;

    public string Create(User user)
    {
        var token = _random.Next().ToString();
        _sessions[token] = (user, DateTime.Now + Lifetime);
        return token;
    }

    public User? GetUser(string token) =>
        _sessions.TryGetValue(token, out var session) && session.Expires >= DateTime.Now
            ? session.User
            : null;

    public bool Has(string tenant, string name) =>
        _sessions.Values.Any(s => s.User.Tenant + s.User.Name == tenant + name);

    public void Cleanup()
    {
        foreach (var token in _sessions.Keys.ToList().Where(t => GetUser(t) == null))
            _sessions.Remove(token);
    }
}
