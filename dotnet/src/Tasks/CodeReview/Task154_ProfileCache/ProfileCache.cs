namespace Tasks.CodeReview.Task154_ProfileCache;

// ============================================================================
// Задача 154 (code review): кэш профилей пользователей
// ============================================================================
//
// Кэш стоит перед медленным сервисом профилей и вызывается из многих запросов
// одновременно. В проде изредка падает и отдаёт устаревшие данные.
//
// Что должен делать класс:
//   • GetAsync(login) возвращает профиль; повторный вызов берёт из кэша.
//   • Логин регистронезависим.
//   • Одновременные запросы одного логина вызывают loader один раз.
//   • Ошибка загрузки не кэшируется.
//   • Отмена одного ждущего отменяет только его ожидание, но не общую загрузку.
//   • Invalidate(login) во время загрузки: результат этой загрузки в кэше
//     не остаётся, следующий GetAsync загружает заново.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task154_"
// ============================================================================

public sealed record Profile(string Login, int Version);

public interface IProfileLoader
{
    Task<Profile> LoadAsync(string login, CancellationToken cancellationToken);
}

public sealed class ProfileCache(IProfileLoader loader)
{
    private readonly Dictionary<string, Profile> _cache = new();

    public async Task<Profile> GetAsync(string login, CancellationToken cancellationToken = default)
    {
        if (_cache.ContainsKey(login))
            return _cache[login];

        var profile = await loader.LoadAsync(login, cancellationToken);
        _cache[login] = profile;
        return profile;
    }

    public void Invalidate(string login) => _cache.Remove(login);
}
