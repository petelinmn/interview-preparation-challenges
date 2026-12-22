namespace Tasks.InterviewTasks.Task106_CheckpointSync.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 106. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Курсор стабилен, если данные меняются во время листания?
//   • Как узнать об удалённых в CRM пользователях? (Листанием их не видно:
//     нужен отдельный поток событий или полная сверка.)
//   • Может ли запуститься два экземпляра синхронизации одновременно?
//     (Тогда нужна блокировка — иначе они будут перетирать контрольную
//     точку друг друга.)
//
// Порядок «записать, потом сохранить курсор» даёт доставку «хотя бы один
// раз». Если процесс упадёт между Upsert и Save, следующий запуск
// повторит страницу — пользователи запишутся второй раз. Поэтому нужен
// Upsert (идемпотентная запись), а не Insert, который упал бы на дубле.
// Обратный порядок теряет данные: курсор сдвинут, а страница не записана,
// и её больше никто не прочитает.
//
// Защита от зацикливания. Ошибка в API (или в нашем коде) может вернуть
// тот же курсор, и фоновая задача будет вечно гонять одну страницу,
// нагружая CRM. Дешёвая проверка по HashSet превращает вечный цикл
// в понятную ошибку. Проверяем ДО записи страницы: данным с явно
// сломанной страницы доверять не стоит.
//
// Предел страниц за запуск: синхронизация не занимает процесс навсегда,
// а продолжение обеспечивает контрольная точка.
//
// После последней страницы контрольная точка сбрасывается в null:
// следующий запуск — новый полный проход. (Альтернатива — инкрементальная
// синхронизация по «изменено после», её стоит предложить как развитие.)
//
// Что обычно спрашивают дальше:
//   • Инкрементальная синхронизация по updatedAt и проблема одинаковых
//     меток времени на границе страниц.
//   • Ограничение скорости запросов к CRM (задача 3).
//   • Повтор упавшей страницы с паузой (задача 15) вместо падения всего
//     запуска.
// ============================================================================

public sealed record ExternalUser(string Id, string Email);

public sealed record Page(IReadOnlyList<ExternalUser> Items, string? NextCursor);

public interface IExternalUserApi
{
    Task<Page> GetPage(string? cursor, CancellationToken cancellationToken);
}

public interface ILocalUserStore
{
    Task Upsert(IReadOnlyList<ExternalUser> users, CancellationToken cancellationToken);
}

public interface ICheckpointStore
{
    Task<string?> Load();

    Task Save(string? cursor);
}

public sealed record SyncReport(int Pages, int Users, bool Completed);

public class UserSync
{
    private readonly IExternalUserApi _api;
    private readonly ILocalUserStore _store;
    private readonly ICheckpointStore _checkpoints;
    private readonly int _maxPages;

    public UserSync(IExternalUserApi api, ILocalUserStore store, ICheckpointStore checkpoints, int maxPages = 1000)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(checkpoints);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPages, 1);

        _api = api;
        _store = store;
        _checkpoints = checkpoints;
        _maxPages = maxPages;
    }

    public async Task<SyncReport> RunAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cursor = await _checkpoints.Load();
        var seen = new HashSet<string>();
        if (cursor is not null)
            seen.Add(cursor);

        var pages = 0;
        var users = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var page = await _api.GetPage(cursor, cancellationToken);

            if (page.NextCursor is not null && !seen.Add(page.NextCursor))
                throw new InvalidOperationException(
                    $"API returned cursor '{page.NextCursor}' that was already visited: pagination loop.");

            if (page.Items.Count > 0)
                await _store.Upsert(page.Items, cancellationToken);

            pages++;
            users += page.Items.Count;

            // Курсор сохраняется только после успешной записи страницы.
            await _checkpoints.Save(page.NextCursor);

            if (page.NextCursor is null)
                return new SyncReport(pages, users, Completed: true);

            if (pages >= _maxPages)
                return new SyncReport(pages, users, Completed: false);

            cursor = page.NextCursor;
        }
    }
}
