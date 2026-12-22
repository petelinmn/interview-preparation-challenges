namespace Tasks.InterviewTasks.Task106_CheckpointSync;

// ============================================================================
// Задача 106: синхронизация пользователей по страницам с контрольной точкой
// ============================================================================
//
// Контекст. Раз в час фоновая задача копирует пользователей из внешней
// CRM в локальную базу. CRM отдаёт данные страницами: каждая страница
// содержит курсор следующей. Пользователей сотни тысяч, синхронизация
// идёт долго, и процесс может упасть посередине. Начинать каждый раз
// сначала дорого, поэтому прогресс сохраняется в контрольной точке
// (checkpoint).
//
// Требования:
//   1. Синхронизация начинается с курсора из ICheckpointStore.Load()
//      (null — с начала).
//   2. Для каждой страницы: если в ней есть пользователи — Upsert, потом
//      Save(NextCursor). Контрольная точка сдвигается только после
//      успешного Upsert. Пустая страница с курсором — просто идём дальше
//      (Upsert не вызывается, Save вызывается).
//   3. NextCursor == null — последняя страница: Save(null), чтобы
//      следующий запуск начал сначала. Completed = true.
//   4. Ошибка GetPage или Upsert пробрасывается наружу. Контрольная точка
//      остаётся на последней успешной странице.
//   5. Защита от зацикливания: если API вернул NextCursor, который уже был
//      в этом запуске (включая стартовый), -> InvalidOperationException.
//      Эта страница не записывается, и контрольная точка не сдвигается.
//   6. За один запуск — не больше maxPages страниц. Достигли предела —
//      выходим с Completed = false (контрольная точка уже сохранена,
//      следующий запуск продолжит).
//   7. cancellationToken передаётся в GetPage и Upsert и проверяется
//      перед каждой страницей. Отмена -> OperationCanceledException.
//   8. Pages — сколько страниц обработано, Users — сколько пользователей
//      записано за этот запуск.
//   9. Зависимость null -> ArgumentNullException. maxPages < 1 ->
//      ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Что если пользователь изменился,
//     пока мы листаем? Можно ли записать одного пользователя дважды?
//     Как удалять пользователей, которых больше нет в CRM?)
//   • Почему контрольная точка сохраняется ПОСЛЕ записи, а не до?
//     Что будет в обратном порядке, если процесс упадёт между ними?
//   • Почему нужен Upsert, а не Insert?
//   • Зачем защита от зацикливания, если API «никогда так не делает»?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task106"
//
// Подсказки, если застрянешь (читай по одной):
//   1. HashSet<string> уже виденных курсоров.
//   2. Цикл while (true) с тремя выходами: последняя страница, предел
//      страниц, исключение.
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
    public UserSync(IExternalUserApi api, ILocalUserStore store, ICheckpointStore checkpoints, int maxPages = 1000)
    {
        throw new NotImplementedException();
    }

    public Task<SyncReport> RunAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
