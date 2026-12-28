using System.Collections.Concurrent;

namespace Tasks.CodeReview.Task154_ProfileCache.Solution;

// Замечания к исходному коду:
//   1. Dictionary не потокобезопасен: параллельная запись может испортить его.
//   2. Check-then-act через await: все одновременные запросы идут в loader.
//   3. Нет StringComparer.OrdinalIgnoreCase.
//   4. Invalidate во время загрузки ничего не делает, и старый результат
//      потом оседает в кэше.
//   5. Токен первого вызывающего управляет загрузкой. Если кэшировать Task,
//      его отмена уронит всех ждущих.
//
// Идея: храним Lazy<Task>. Lazy гарантирует один запуск, Invalidate убирает
// запись, а уже идущая загрузка в кэш ничего не возвращает: записи там нет.

public sealed record Profile(string Login, int Version);

public interface IProfileLoader
{
    Task<Profile> LoadAsync(string login, CancellationToken cancellationToken);
}

public sealed class ProfileCache(IProfileLoader loader)
{
    private readonly ConcurrentDictionary<string, Lazy<Task<Profile>>> _cache =
        new(StringComparer.OrdinalIgnoreCase);

    public Task<Profile> GetAsync(string login, CancellationToken cancellationToken = default)
    {
        var entry = _cache.GetOrAdd(login, key => new Lazy<Task<Profile>>(() => LoadAsync(key)));
        return entry.Value.WaitAsync(cancellationToken);
    }

    public void Invalidate(string login) => _cache.TryRemove(login, out _);

    private async Task<Profile> LoadAsync(string login)
    {
        // Yield: чтобы синхронное исключение loader'а не застряло в Lazy
        // и удаление ниже выполнилось уже после добавления записи.
        await Task.Yield();
        try
        {
            return await loader.LoadAsync(login, CancellationToken.None);
        }
        catch
        {
            _cache.TryRemove(login, out _);
            throw;
        }
    }
}
