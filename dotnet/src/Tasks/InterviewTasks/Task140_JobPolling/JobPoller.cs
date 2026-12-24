namespace Tasks.InterviewTasks.Task140_JobPolling;

// ============================================================================
// Задача 140: ожидание завершения фоновой операции (polling)
// ============================================================================
//
// Контекст. Внешний сервис запускает долгую операцию и отдаёт её id.
// Результата придётся ждать опросом: «ну что, готово?».
//
// Требования (WaitAsync):
//   1. jobId пустой -> ArgumentException.
//   2. Первый опрос — сразу, без паузы. Если операция уже в конечном
//      состоянии (Succeeded или Failed), возвращаем её статус. Failed — это
//      нормальный результат, а не исключение.
//   3. Пока Pending или Running — пауза и новый опрос. Паузы растут:
//      1 с, 2 с, 4 с, 8 с, потом 10 с (потолок MaxDelay) и дальше по 10 с.
//      Паузу делает функция delay (подставляется в тестах).
//   4. Не больше MaxPolls опросов всего. Если за это время операция не
//      завершилась -> TimeoutException. После последнего опроса пауза
//      не делается.
//   5. Ошибка опроса (исключение клиента) — временная: терпим до
//      MaxConsecutiveErrors ошибок подряд. Любой успешный опрос сбрасывает
//      счётчик. Ошибка сверх лимита пробрасывается как есть. Опрос с
//      ошибкой тоже считается в MaxPolls и после него тоже пауза.
//   6. Отмена (ct): прерывает и паузу, и опрос. Исключение отмены
//      пробрасывается (не считается временной ошибкой). ct передаётся клиенту.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Есть ли webhook вместо опроса?
//      Какой максимум ожидания? Можно ли узнать прогресс?)
//   • Зачем паузы растут, а не фиксированные? Что такое jitter и зачем он,
//      когда опрашивают тысячи клиентов?
//   • Чем временная ошибка отличается от постоянной?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task140_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Цикл for по номеру опроса; пауза в конце итерации, если опрос
//      не последний.
//   2. try/catch вокруг GetStatusAsync с фильтром
//      `when (!ct.IsCancellationRequested)`.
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

    public JobPoller(IJobClient client, Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        throw new NotImplementedException();
    }

    public Task<JobStatus> WaitAsync(string jobId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
