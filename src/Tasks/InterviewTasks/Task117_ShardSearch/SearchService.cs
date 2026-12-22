namespace Tasks.InterviewTasks.Task117_ShardSearch;

// ============================================================================
// Задача 117: поиск по шардам
// ============================================================================
//
// Контекст. Индекс поиска разбит на шарды (сегменты). Чтобы ответить на
// запрос, нужно опросить все шарды, собрать их лучшие результаты и выбрать
// общий топ. Шарды иногда тормозят или падают. Пользователю лучше показать
// почти полный ответ быстро, чем идеальный — через минуту.
//
// Требования:
//   1. Конструктор: список шардов (null или пустой -> исключение
//      ArgumentNullException / ArgumentException), таймаут на шард (> 0)
//      и maxFailedShards (>= 0), иначе ArgumentOutOfRangeException.
//   2. SearchAsync(query, topK): query пустой -> ArgumentException,
//      topK < 1 -> ArgumentOutOfRangeException.
//   3. Все шарды опрашиваются одновременно, каждому передаётся limit = topK.
//   4. Шард, который бросил исключение (в том числе синхронно) или не
//      ответил за таймаут, считается упавшим. Шард может не слушать
//      токен — ждать его дольше таймаута нельзя.
//   5. Упавших больше maxFailedShards -> SearchUnavailableException.
//      Иначе ответ строится из тех, кто ответил.
//   6. Hits — общий топ-K: по убыванию Score, при равном Score — по
//      DocumentId (ordinal). Документ может прийти от нескольких шардов
//      (реплики) — в ответе он один раз, с максимальным Score.
//   7. FailedShards — имена упавших шардов в порядке списка шардов.
//      IsPartial = есть хотя бы один упавший.
//   8. Отмена вызывающим -> OperationCanceledException (это не падение
//      шардов).
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Сколько шардов? Важнее полнота
//     или скорость? Можно ли показать «частичный» ответ?)
//   • Почему каждый шард просим ровно topK, а не topK / число шардов?
//   • Как отличить таймаут шарда от отмены вызывающим?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task117"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Отдельный async-метод на шард возвращает (hits или null при
//      падении) и никогда не бросает, кроме отмены вызывающим.
//   2. Связанный токен + CancelAfter + WaitAsync.
//   3. Дедупликация: Dictionary<string, double> с максимумом,
//      потом OrderByDescending(Score).ThenBy(Id, StringComparer.Ordinal).Take(topK).
// ============================================================================

public sealed record SearchHit(string DocumentId, double Score);

public interface ISearchShard
{
    string Name { get; }
    Task<IReadOnlyList<SearchHit>> Search(string query, int limit, CancellationToken cancellationToken);
}

public sealed record SearchResponse(IReadOnlyList<SearchHit> Hits, IReadOnlyList<string> FailedShards, bool IsPartial);

public sealed class SearchUnavailableException(IReadOnlyList<string> failedShards)
    : Exception($"Too many shards failed: {string.Join(", ", failedShards)}.")
{
    public IReadOnlyList<string> FailedShards { get; } = failedShards;
}

public class SearchService
{
    public SearchService(IReadOnlyList<ISearchShard> shards, TimeSpan shardTimeout, int maxFailedShards)
    {
        throw new NotImplementedException();
    }

    public Task<SearchResponse> SearchAsync(string query, int topK, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
