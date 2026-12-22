namespace Tasks.InterviewTasks.Task120_Hedging.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 120. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Запрос идемпотентный? Хеджировать можно только то, что безопасно
//     выполнить несколько раз: чтение, идемпотентную запись. Платёж
//     хеджировать нельзя.
//   • Сколько лишней нагрузки допустимо? Каждый хедж — лишний запрос.
//   • Как выбирать hedgeDelay? Обычно это 95-й перцентиль времени ответа:
//     хеджируется только 5% самых медленных запросов, а «хвост»
//     задержек срезается.
//
// Хеджирование и повторы. Повтор начинается после ошибки или таймаута
// и отменяет предыдущую попытку. Хедж начинается, пока первая попытка
// ещё идёт, и не отменяет её: медленная реплика может ответить первой.
//
// Состояние цикла:
//   • running — запросы в полёте, с индексом реплики;
//   • delayTask — пауза до следующего хеджа (нет, если реплики кончились);
//   • errors — ошибки по индексу реплики, для итогового AggregateException.
//
// Цикл ждёт WhenAny(все запросы + пауза):
//   • сработала пауза -> следующая реплика (StartNext);
//   • запрос успешен -> результат, остальное отменится в finally;
//   • запрос упал -> записать ошибку и сразу запустить следующую реплику.
//     Ждать паузу бессмысленно: эта реплика уже не ответит. StartNext
//     отменяет старую паузу и заводит новую.
//
// Отмена вызывающим. Реплика может не слушать токен, поэтому ожидание
// обёрнуто в WaitAsync(cancellationToken): метод выходит сразу.
//
// Ненаблюдаемые исключения. После выхода в полёте остаются проигравшие
// запросы. Если такой запрос потом упадёт, а его Task никто не ждёт,
// исключение станет «ненаблюдаемым» (событие UnobservedTaskException).
// ContinueWith с OnlyOnFaulted читает .Exception и тем самым помечает его
// наблюдённым. См. задачу 109.
//
// Что обычно спрашивают дальше:
//   • Ограничение доли хеджей: не больше 5% запросов, иначе при общей
//     деградации хеджи удвоят нагрузку и добьют систему.
//   • Адаптивный hedgeDelay по скользящему перцентилю.
//   • Готовое решение: Polly v8 HedgingStrategy.
// ============================================================================

public interface IReplica
{
    Task<string> Get(string key, CancellationToken cancellationToken);
}

public class HedgedClient
{
    private readonly IReplica[] _replicas;
    private readonly TimeSpan _hedgeDelay;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    public HedgedClient(
        IReadOnlyList<IReplica> replicas,
        TimeSpan hedgeDelay,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        ArgumentNullException.ThrowIfNull(replicas);
        if (replicas.Count == 0)
            throw new ArgumentException("At least one replica is required.", nameof(replicas));
        if (hedgeDelay <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(hedgeDelay));

        _replicas = replicas.ToArray();
        _hedgeDelay = hedgeDelay;
        _delay = delay ?? ((duration, ct) => Task.Delay(duration, ct));
    }

    public async Task<string> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        using var all = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var running = new Dictionary<Task<string>, int>();
        var errors = new Exception?[_replicas.Length];
        var next = 0;
        CancellationTokenSource? delayCts = null;
        Task? delayTask = null;

        void StartNext()
        {
            var index = next++;
            running.Add(CallAsync(_replicas[index], key, all.Token), index);

            delayCts?.Cancel();
            delayCts?.Dispose();
            delayCts = null;
            delayTask = null;

            if (next < _replicas.Length)
            {
                delayCts = CancellationTokenSource.CreateLinkedTokenSource(all.Token);
                delayTask = _delay(_hedgeDelay, delayCts.Token);
            }
        }

        try
        {
            StartNext();

            while (true)
            {
                var waitOn = new List<Task>(running.Keys);
                if (delayTask is not null)
                    waitOn.Add(delayTask);

                var done = await Task.WhenAny(waitOn).WaitAsync(cancellationToken);

                if (done == delayTask)
                {
                    StartNext();
                    continue;
                }

                var attempt = (Task<string>)done;
                var index = running[attempt];
                running.Remove(attempt);

                if (attempt.IsCompletedSuccessfully)
                    return attempt.Result;

                errors[index] = attempt.Exception?.InnerException
                    ?? new OperationCanceledException($"Replica {index} was cancelled.");

                if (next < _replicas.Length)
                    StartNext();
                else if (running.Count == 0)
                    throw new AggregateException(errors.Where(e => e is not null).Select(e => e!));
            }
        }
        finally
        {
            all.Cancel();
            delayCts?.Cancel();
            delayCts?.Dispose();
            foreach (var task in running.Keys)
                Observe(task);
            if (delayTask is not null)
                Observe(delayTask);
        }
    }

    private static async Task<string> CallAsync(IReplica replica, string key, CancellationToken cancellationToken)
    {
        // async-обёртка: синхронное исключение реплики тоже станет упавшей задачей.
        return await replica.Get(key, cancellationToken);
    }

    private static void Observe(Task task) =>
        task.ContinueWith(
            static t => _ = t.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
}
