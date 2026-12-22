namespace Tasks.InterviewTasks.Task117_ShardSearch.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 117. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Сколько шардов и насколько они равномерны?
//   • Что важнее: полный ответ или быстрый? Сколько упавших шардов
//     допустимо? Это и есть maxFailedShards.
//   • Есть ли реплики? Если да, один документ может прийти дважды.
//
// Почему каждый шард просим topK. Документы распределены по шардам
// произвольно: все 10 лучших могут лежать в одном шарде. Если попросить
// у каждого topK / N, лучшие результаты потеряются. Поэтому у каждого
// просим полный topK, а потом сливаем и обрезаем.
//
// Fan-out с таймаутом. Каждый шард оборачивается в QueryShardAsync:
// связанный токен с CancelAfter, WaitAsync на случай шарда, который
// не слушает токен, и catch, который превращает любую ошибку в null.
// Время ответа — max(самый медленный здоровый шард, таймаут), а не сумма.
//
// Таймаут или отмена вызывающим? Если отменён исходный токен — пусть
// летит наружу. Иначе это падение шарда. Фильтр when
// (!cancellationToken.IsCancellationRequested) пропускает отмену
// вызывающим мимо catch.
//
// Слияние: словарь «документ -> лучший Score» убирает дубли реплик,
// затем сортировка с детерминированным тай-брейком по DocumentId.
// Без тай-брейка порядок равных результатов зависел бы от того, какой
// шард ответил первым, и страница поиска «прыгала» бы между запросами.
//
// Сложность слияния: O(N·K·log(N·K)). Для больших N·K лучше куча размера
// K (PriorityQueue) — O(N·K·log K).
//
// Что обычно спрашивают дальше:
//   • Хеджирование: если реплика шарда медлит, спросить другую
//     (задача 120).
//   • Пагинация: страница 100 требует topK = 1000 от каждого шарда —
//     поэтому глубокую пагинацию ограничивают или делают через курсор.
//   • Ранний ответ: не ждать таймаут, если уже ответили все, кроме одного,
//     а его вклад заведомо не попадёт в топ.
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
    private readonly ISearchShard[] _shards;
    private readonly TimeSpan _shardTimeout;
    private readonly int _maxFailedShards;

    public SearchService(IReadOnlyList<ISearchShard> shards, TimeSpan shardTimeout, int maxFailedShards)
    {
        ArgumentNullException.ThrowIfNull(shards);
        if (shards.Count == 0)
            throw new ArgumentException("At least one shard is required.", nameof(shards));
        if (shardTimeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(shardTimeout));
        ArgumentOutOfRangeException.ThrowIfNegative(maxFailedShards);

        _shards = shards.ToArray();
        _shardTimeout = shardTimeout;
        _maxFailedShards = maxFailedShards;
    }

    public async Task<SearchResponse> SearchAsync(string query, int topK, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentException("Query is required.", nameof(query));
        ArgumentOutOfRangeException.ThrowIfLessThan(topK, 1);

        var results = await Task.WhenAll(_shards.Select(s => QueryShardAsync(s, query, topK, cancellationToken)));

        var failed = new List<string>();
        var best = new Dictionary<string, double>();

        for (var i = 0; i < _shards.Length; i++)
        {
            if (results[i] is not { } hits)
            {
                failed.Add(_shards[i].Name);
                continue;
            }

            foreach (var hit in hits)
            {
                if (!best.TryGetValue(hit.DocumentId, out var score) || hit.Score > score)
                    best[hit.DocumentId] = hit.Score;
            }
        }

        if (failed.Count > _maxFailedShards)
            throw new SearchUnavailableException(failed);

        var top = best
            .Select(p => new SearchHit(p.Key, p.Value))
            .OrderByDescending(h => h.Score)
            .ThenBy(h => h.DocumentId, StringComparer.Ordinal)
            .Take(topK)
            .ToList();

        return new SearchResponse(top, failed, failed.Count > 0);
    }

    private async Task<IReadOnlyList<SearchHit>?> QueryShardAsync(
        ISearchShard shard, string query, int limit, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_shardTimeout);

        try
        {
            return await shard.Search(query, limit, timeout.Token).WaitAsync(timeout.Token);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Таймаут или ошибка шарда. В реальном коде — лог и метрика.
            return null;
        }
    }
}
