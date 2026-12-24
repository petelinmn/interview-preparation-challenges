namespace Tasks.InterviewTasks.Task140_JobPolling.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 140. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Можно ли получить уведомление (webhook, SSE, long polling)? Опрос —
//     запасной вариант: он нагружает сервис и добавляет задержку до паузы.
//   • Какой общий срок ожидания допустим и что делать по его окончании?
//
// Разбор.
//   • Экспоненциальная пауза. Первые опросы частые: короткие операции
//     завершаются быстро и мы быстро узнаем. Если операция долгая, чаще
//     опрашивать бессмысленно: пауза растёт, но не выше потолка, чтобы
//     не ждать минуты после готовности.
//   • Jitter. Если тысяча клиентов стартовала одновременно, все их опросы
//     совпадут по времени. Случайная добавка к паузе (±20%) размазывает
//     нагрузку. Здесь не добавлен ради детерминированных тестов.
//   • Failed — это результат. Исключение означало бы «не удалось узнать»,
//     а не «операция не удалась».
//   • Ошибки опроса. Одиночный сбой сети не должен ронять ожидание:
//     терпим несколько подряд, но не бесконечно. Если ошибки продолжаются,
//     пробрасываем последнюю как есть.
//   • Отмена. Фильтр when (!ct.IsCancellationRequested) не даёт принять
//     отмену за временную ошибку.
//
// Что обычно спрашивают дальше:
//   • Как ограничить общее время (CancelAfter, TimeProvider)?
//   • Как опрашивать много операций одним запросом?
// ============================================================================

public enum JobState
{
    Pending,
    Running,
    Succeeded,
    Failed,
}

public sealed record JobStatus(JobState State, string? Result = null, string? Error = null);

public interface IJobClient
{
    Task<JobStatus> GetStatusAsync(string jobId, CancellationToken ct);
}

public class JobPoller
{
    public static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(10);
    public const int MaxPolls = 20;
    public const int MaxConsecutiveErrors = 3;

    private readonly IJobClient _client;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    public JobPoller(IJobClient client, Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _delay = delay ?? ((duration, ct) => Task.Delay(duration, ct));
    }

    public async Task<JobStatus> WaitAsync(string jobId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        var pause = InitialDelay;
        var errors = 0;

        for (var poll = 1; poll <= MaxPolls; poll++)
        {
            try
            {
                var status = await _client.GetStatusAsync(jobId, ct);
                errors = 0;
                if (status.State is JobState.Succeeded or JobState.Failed)
                    return status;
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                if (++errors > MaxConsecutiveErrors)
                    throw;
            }

            if (poll == MaxPolls)
                break;

            await _delay(pause, ct);
            pause = TimeSpan.FromTicks(Math.Min(pause.Ticks * 2, MaxDelay.Ticks));
        }

        throw new TimeoutException($"Операция {jobId} не завершилась за {MaxPolls} опросов");
    }
}
